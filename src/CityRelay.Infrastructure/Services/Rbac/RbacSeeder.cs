using CityRelay.Application.Common;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Permissions;
using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Audits;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Rbac;

/// <summary>
/// 后台角色与权限初始化种子（RBAC）。
/// </summary>
/// <remarks>
/// 1. 按编码幂等写入默认角色（PLATFORM_ADMIN、PLATFORM_AUDITOR）与默认权限；
/// 已存在记录不覆盖名称、状态等人工调整结果。
/// 2. 默认角色权限映射仅在角色首次创建时写入；已存在角色的权限以
/// 角色权限管理接口的调整为最终状态，重启不会回填已被撤销的默认权限。
/// 3. 可通过配置 <see cref="BootstrapAdminUserIdsConfigKey"/>
/// （环境变量 <c>Rbac__BootstrapAdminUserIds</c>，逗号分隔的用户 ID）
/// 为已存在用户授予平台管理员角色，授予过程写入系统审计日志。
/// 种子数据写入本身不产生审计日志（不属于管理员操作）。
/// </remarks>
public static class RbacSeeder
{
    /// <summary>
    /// 首个管理员用户 ID 列表的配置键。
    /// </summary>
    public const string BootstrapAdminUserIdsConfigKey = "Rbac:BootstrapAdminUserIds";

    /// <summary>
    /// 解析逗号/分号/空白分隔的用户 ID 列表；无法解析或非正数的项被忽略。
    /// </summary>
    public static IReadOnlyList<long> ParseUserIds(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        var ids = new List<long>();

        foreach (var part in raw.Split(
                     [',', ';', ' ', '\t', '\r', '\n'],
                     StringSplitOptions.RemoveEmptyEntries |
                     StringSplitOptions.TrimEntries))
        {
            if (long.TryParse(part, out var id) && id > 0)
            {
                ids.Add(id);
            }
        }

        return ids;
    }

    /// <summary>
    /// 幂等写入默认角色、默认权限与默认角色权限映射，并按需授予首个管理员。
    /// </summary>
    public static async Task SeedAsync(
        CityRelayDbContext dbContext,
        IRequestContext requestContext,
        IEnumerable<long>? bootstrapAdminUserIds = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(requestContext);

        var now = DateTime.UtcNow;

        var existingRoles = await dbContext.Roles
            .ToListAsync(cancellationToken);

        var rolesByCode = existingRoles.ToDictionary(
            x => x.RoleCode,
            StringComparer.OrdinalIgnoreCase);

        var createdRoles = new List<Role>();

        foreach (var definition in RbacRules.DefaultRoles)
        {
            if (rolesByCode.ContainsKey(definition.Code))
            {
                continue;
            }

            var role = new Role
            {
                RoleCode = definition.Code,
                RoleName = definition.Name,
                Description = definition.Description,
                IsSystem = true,
                IsEnabled = BackendRoleStatus.Enabled,
                CreatedAt = now,
                UpdatedAt = now
            };

            dbContext.Roles.Add(role);
            rolesByCode[definition.Code] = role;
            createdRoles.Add(role);
        }

        var existingPermissions = await dbContext.Permissions
            .ToListAsync(cancellationToken);

        var permissionsByCode = existingPermissions.ToDictionary(
            x => x.PermissionCode,
            StringComparer.OrdinalIgnoreCase);

        foreach (var definition in RbacRules.DefaultPermissions)
        {
            if (permissionsByCode.ContainsKey(definition.Code))
            {
                continue;
            }

            var permission = new Permission
            {
                PermissionCode = definition.Code,
                PermissionName = definition.Name,
                ModuleCode = definition.ModuleCode,
                Description = definition.Description,
                IsEnabled = true,
                CreatedAt = now
            };

            dbContext.Permissions.Add(permission);
            permissionsByCode[definition.Code] = permission;
        }

        if (dbContext.ChangeTracker.HasChanges())
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        foreach (var role in createdRoles)
        {
            var definition = RbacRules.DefaultRoles.First(
                x => string.Equals(x.Code, role.RoleCode, StringComparison.Ordinal));

            foreach (var permissionCode in definition.PermissionCodes)
            {
                var permission = permissionsByCode[permissionCode];

                var mapped = await dbContext.RolePermissions
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.RoleId == role.Id && x.PermissionId == permission.Id,
                        cancellationToken);

                if (mapped)
                {
                    continue;
                }

                dbContext.RolePermissions.Add(
                    new RolePermission
                    {
                        RoleId = role.Id,
                        PermissionId = permission.Id,
                        CreatedAt = now
                    });
            }
        }

        if (dbContext.ChangeTracker.HasChanges())
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (bootstrapAdminUserIds is null)
        {
            return;
        }

        var adminRole = rolesByCode[PlatformRoleCodes.PlatformAdmin];
        var writer = new AuditLogWriter(dbContext, requestContext);

        foreach (var userId in bootstrapAdminUserIds.Distinct())
        {
            if (userId <= 0)
            {
                continue;
            }

            var userExists = await dbContext.Users
                .AsNoTracking()
                .AnyAsync(x => x.Id == userId, cancellationToken);

            if (!userExists)
            {
                continue;
            }

            var assigned = await dbContext.UserRoles
                .AsNoTracking()
                .AnyAsync(
                    x => x.UserId == userId && x.RoleId == adminRole.Id,
                    cancellationToken);

            if (assigned)
            {
                continue;
            }

            var userRole = new UserRole
            {
                UserId = userId,
                RoleId = adminRole.Id,
                AssignedByUserId = null,
                AssignedAt = DateTime.UtcNow
            };

            dbContext.UserRoles.Add(userRole);

            var auditLog = writer.Add(
                new AuditLogEntry
                {
                    ActorUserId = null,
                    ActorType = AuditOperatorType.System,
                    ModuleCode = AuditLogCodes.Modules.Rbac,
                    ActionCode = AuditLogCodes.Actions.UserRoleAssign,
                    ResourceType = AuditLogCodes.ResourceTypes.User,
                    ResourceId = userId.ToString(),
                    ActionResult = AuditActionResult.Success,
                    ActionSummary =
                        $"启动配置授予用户 {userId} 平台管理员角色（{PlatformRoleCodes.PlatformAdmin}）。"
                });

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                // 并发启动时的重复授予：已由唯一约束拦截，清理跟踪后忽略。
                dbContext.ChangeTracker.Clear();
                _ = auditLog;
                _ = userRole;
            }
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlException
               && sqlException.Number is 2601 or 2627;
    }
}
