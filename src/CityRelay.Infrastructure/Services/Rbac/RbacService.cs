using CityRelay.Application.Rbac;
using CityRelay.Application.Rbac.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Permissions;
using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Audits;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Rbac;

/// <summary>
/// 后台角色与权限管理服务实现（RBAC）。
/// </summary>
/// <remarks>
/// 所有操作要求操作人账户状态正常且持有 RBAC_MANAGE 权限；
/// 拒绝时写入失败审计并抛出 UnauthorizedAccessException。
/// 写操作与成功审计在同一事务提交。
/// </remarks>
public sealed class RbacService : IRbacService
{
    private readonly CityRelayDbContext _dbContext;
    private readonly AuditLogWriter _auditLogWriter;

    public RbacService(
        CityRelayDbContext dbContext,
        AuditLogWriter auditLogWriter)
    {
        _dbContext = dbContext;
        _auditLogWriter = auditLogWriter;
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.RbacQuery,
            AuditLogCodes.ResourceTypes.Role,
            null,
            "无权查询后台角色，已拒绝。",
            cancellationToken);

        var roles = await _dbContext.Roles
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

        return roles.Select(MapRole).ToList();
    }

    public async Task<RoleDto> CreateRoleAsync(
        long operatorUserId,
        CreateRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.RoleCreate,
            AuditLogCodes.ResourceTypes.Role,
            null,
            "无权创建后台角色，已拒绝。",
            cancellationToken);

        var roleCode = RbacRules.NormalizeRoleCode(request.RoleCode);
        var roleName = RbacRules.NormalizeRoleName(request.RoleName);
        var description = RbacRules.NormalizeRoleDescription(request.Description);

        var exists = await _dbContext.Roles
            .AsNoTracking()
            .AnyAsync(x => x.RoleCode == roleCode, cancellationToken);

        if (exists)
        {
            await RecordFailureAsync(
                operatorUserId,
                AuditLogCodes.Actions.RoleCreate,
                AuditLogCodes.ResourceTypes.Role,
                roleCode,
                $"创建后台角色 {roleCode} 被拒绝：角色编码已存在。",
                cancellationToken);

            throw new InvalidOperationException("角色编码已存在。");
        }

        var now = DateTime.UtcNow;
        var role = new Role
        {
            RoleCode = roleCode,
            RoleName = roleName,
            Description = description,
            IsSystem = false,
            IsEnabled = BackendRoleStatus.Enabled,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Roles.Add(role);

        var auditLog = _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = AuditLogCodes.Actions.RoleCreate,
                ResourceType = AuditLogCodes.ResourceTypes.Role,
                ResourceId = roleCode,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"创建后台角色 {roleCode}（{roleName}）。"
            });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            _dbContext.Entry(role).State = EntityState.Detached;
            _dbContext.Entry(auditLog).State = EntityState.Detached;

            throw new InvalidOperationException("角色编码已存在。");
        }

        return MapRole(role);
    }

    public async Task<RoleDto> UpdateRoleAsync(
        long operatorUserId,
        long roleId,
        UpdateRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.RoleUpdate,
            AuditLogCodes.ResourceTypes.Role,
            roleId.ToString(),
            "无权修改后台角色，已拒绝。",
            cancellationToken);

        if (request.RowVersion is null || request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        var roleName = RbacRules.NormalizeRoleName(request.RoleName);
        var description = RbacRules.NormalizeRoleDescription(request.Description);

        var role = await _dbContext.Roles
            .SingleOrDefaultAsync(x => x.Id == roleId, cancellationToken);

        if (role is null)
        {
            throw new KeyNotFoundException("角色不存在。");
        }

        // 将客户端读取到的版本作为并发检查基准。
        _dbContext.Entry(role)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        role.RoleName = roleName;
        role.Description = description;
        role.UpdatedAt = DateTime.UtcNow;

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = AuditLogCodes.Actions.RoleUpdate,
                ResourceType = AuditLogCodes.ResourceTypes.Role,
                ResourceId = role.RoleCode,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"修改后台角色 {role.RoleCode} 名称为 {roleName}。"
            });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _dbContext.ChangeTracker.Clear();

            throw new DbUpdateConcurrencyException(
                "角色已被其他操作修改，请刷新后重试。");
        }

        return MapRole(role);
    }

    public async Task<RoleDto> UpdateRoleStatusAsync(
        long operatorUserId,
        long roleId,
        UpdateRoleStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.IsDefined(request.Status))
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.Status),
                "角色状态取值非法。");
        }

        var enabling = request.Status == BackendRoleStatus.Enabled;
        var actionCode = enabling
            ? AuditLogCodes.Actions.RoleEnable
            : AuditLogCodes.Actions.RoleDisable;

        await EnsureRbacManagerAsync(
            operatorUserId,
            actionCode,
            AuditLogCodes.ResourceTypes.Role,
            roleId.ToString(),
            "无权变更后台角色状态，已拒绝。",
            cancellationToken);

        if (request.RowVersion is null || request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        var role = await _dbContext.Roles
            .SingleOrDefaultAsync(x => x.Id == roleId, cancellationToken);

        if (role is null)
        {
            throw new KeyNotFoundException("角色不存在。");
        }

        if (role.IsEnabled == request.Status)
        {
            return MapRole(role);
        }

        // 将客户端读取到的版本作为并发检查基准。
        _dbContext.Entry(role)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        role.IsEnabled = request.Status;
        role.UpdatedAt = DateTime.UtcNow;

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = actionCode,
                ResourceType = AuditLogCodes.ResourceTypes.Role,
                ResourceId = role.RoleCode,
                ActionResult = AuditActionResult.Success,
                ActionSummary = enabling
                    ? $"启用后台角色 {role.RoleCode}。"
                    : $"禁用后台角色 {role.RoleCode}。"
            });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _dbContext.ChangeTracker.Clear();

            throw new DbUpdateConcurrencyException(
                "角色已被其他操作修改，请刷新后重试。");
        }

        return MapRole(role);
    }

    public async Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(
        long operatorUserId,
        string? moduleCode,
        CancellationToken cancellationToken = default)
    {
        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.RbacQuery,
            AuditLogCodes.ResourceTypes.Permission,
            null,
            "无权查询权限清单，已拒绝。",
            cancellationToken);

        var query = _dbContext.Permissions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(moduleCode))
        {
            var normalizedModule = moduleCode.Trim();
            query = query.Where(x => x.ModuleCode == normalizedModule);
        }

        var permissions = await query
            .OrderBy(x => x.ModuleCode)
            .ThenBy(x => x.PermissionCode)
            .ToListAsync(cancellationToken);

        return permissions.Select(MapPermission).ToList();
    }

    public async Task<PermissionDto> CreatePermissionAsync(
        long operatorUserId,
        CreatePermissionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.PermissionCreate,
            AuditLogCodes.ResourceTypes.Permission,
            null,
            "无权创建权限，已拒绝。",
            cancellationToken);

        var permissionCode = RbacRules.NormalizePermissionCode(request.PermissionCode);
        var permissionName = RbacRules.NormalizePermissionName(request.PermissionName);
        var moduleCode = RbacRules.NormalizeModuleCode(request.ModuleCode);
        var description = RbacRules.NormalizePermissionDescription(request.Description);

        var exists = await _dbContext.Permissions
            .AsNoTracking()
            .AnyAsync(x => x.PermissionCode == permissionCode, cancellationToken);

        if (exists)
        {
            await RecordFailureAsync(
                operatorUserId,
                AuditLogCodes.Actions.PermissionCreate,
                AuditLogCodes.ResourceTypes.Permission,
                permissionCode,
                $"创建权限 {permissionCode} 被拒绝：权限编码已存在。",
                cancellationToken);

            throw new InvalidOperationException("权限编码已存在。");
        }

        var permission = new Permission
        {
            PermissionCode = permissionCode,
            PermissionName = permissionName,
            ModuleCode = moduleCode,
            Description = description,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Permissions.Add(permission);

        var auditLog = _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = AuditLogCodes.Actions.PermissionCreate,
                ResourceType = AuditLogCodes.ResourceTypes.Permission,
                ResourceId = permissionCode,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"创建权限 {permissionCode}（{permissionName}）。"
            });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            _dbContext.Entry(permission).State = EntityState.Detached;
            _dbContext.Entry(auditLog).State = EntityState.Detached;

            throw new InvalidOperationException("权限编码已存在。");
        }

        return MapPermission(permission);
    }

    public async Task<PermissionDto> UpdatePermissionAsync(
        long operatorUserId,
        long permissionId,
        UpdatePermissionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.PermissionUpdate,
            AuditLogCodes.ResourceTypes.Permission,
            permissionId.ToString(),
            "无权修改权限，已拒绝。",
            cancellationToken);

        var permissionName = RbacRules.NormalizePermissionName(request.PermissionName);
        var description = RbacRules.NormalizePermissionDescription(request.Description);

        var permission = await _dbContext.Permissions
            .SingleOrDefaultAsync(x => x.Id == permissionId, cancellationToken);

        if (permission is null)
        {
            throw new KeyNotFoundException("权限不存在。");
        }

        permission.PermissionName = permissionName;
        permission.Description = description;

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = AuditLogCodes.Actions.PermissionUpdate,
                ResourceType = AuditLogCodes.ResourceTypes.Permission,
                ResourceId = permission.PermissionCode,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"修改权限 {permission.PermissionCode} 名称为 {permissionName}。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapPermission(permission);
    }

    public async Task<PermissionDto> UpdatePermissionStatusAsync(
        long operatorUserId,
        long permissionId,
        UpdatePermissionStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var actionCode = request.IsEnabled
            ? AuditLogCodes.Actions.PermissionEnable
            : AuditLogCodes.Actions.PermissionDisable;

        await EnsureRbacManagerAsync(
            operatorUserId,
            actionCode,
            AuditLogCodes.ResourceTypes.Permission,
            permissionId.ToString(),
            "无权变更权限状态，已拒绝。",
            cancellationToken);

        var permission = await _dbContext.Permissions
            .SingleOrDefaultAsync(x => x.Id == permissionId, cancellationToken);

        if (permission is null)
        {
            throw new KeyNotFoundException("权限不存在。");
        }

        if (permission.IsEnabled == request.IsEnabled)
        {
            return MapPermission(permission);
        }

        permission.IsEnabled = request.IsEnabled;

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = actionCode,
                ResourceType = AuditLogCodes.ResourceTypes.Permission,
                ResourceId = permission.PermissionCode,
                ActionResult = AuditActionResult.Success,
                ActionSummary = request.IsEnabled
                    ? $"启用权限 {permission.PermissionCode}。"
                    : $"禁用权限 {permission.PermissionCode}。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapPermission(permission);
    }

    public async Task<IReadOnlyList<RolePermissionDto>> GetRolePermissionsAsync(
        long operatorUserId,
        long roleId,
        CancellationToken cancellationToken = default)
    {
        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.RbacQuery,
            AuditLogCodes.ResourceTypes.Role,
            roleId.ToString(),
            "无权查询角色权限，已拒绝。",
            cancellationToken);

        var roleExists = await _dbContext.Roles
            .AsNoTracking()
            .AnyAsync(x => x.Id == roleId, cancellationToken);

        if (!roleExists)
        {
            throw new KeyNotFoundException("角色不存在。");
        }

        var items = await (
                from rolePermission in _dbContext.RolePermissions.AsNoTracking()
                join permission in _dbContext.Permissions.AsNoTracking()
                    on rolePermission.PermissionId equals permission.Id
                where rolePermission.RoleId == roleId
                orderby permission.PermissionCode
                select new RolePermissionDto
                {
                    RoleId = rolePermission.RoleId,
                    PermissionId = rolePermission.PermissionId,
                    PermissionCode = permission.PermissionCode,
                    PermissionName = permission.PermissionName,
                    ModuleCode = permission.ModuleCode,
                    IsPermissionEnabled = permission.IsEnabled,
                    CreatedAt = rolePermission.CreatedAt
                })
            .ToListAsync(cancellationToken);

        return items;
    }

    public async Task<RolePermissionDto> AssignRolePermissionAsync(
        long operatorUserId,
        long roleId,
        AssignRolePermissionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.RolePermissionAssign,
            AuditLogCodes.ResourceTypes.Role,
            roleId.ToString(),
            "无权为角色分配权限，已拒绝。",
            cancellationToken);

        if (request.PermissionId <= 0)
        {
            throw new ArgumentException("权限 ID 无效。");
        }

        var role = await _dbContext.Roles
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == roleId, cancellationToken);

        if (role is null)
        {
            throw new KeyNotFoundException("角色不存在。");
        }

        var permission = await _dbContext.Permissions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == request.PermissionId,
                cancellationToken);

        if (permission is null)
        {
            throw new KeyNotFoundException("权限不存在。");
        }

        var exists = await _dbContext.RolePermissions
            .AsNoTracking()
            .AnyAsync(
                x => x.RoleId == roleId && x.PermissionId == permission.Id,
                cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException("角色已拥有该权限。");
        }

        var now = DateTime.UtcNow;
        var rolePermission = new RolePermission
        {
            RoleId = roleId,
            PermissionId = permission.Id,
            CreatedAt = now
        };

        _dbContext.RolePermissions.Add(rolePermission);

        var auditLog = _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = AuditLogCodes.Actions.RolePermissionAssign,
                ResourceType = AuditLogCodes.ResourceTypes.Role,
                ResourceId = role.RoleCode,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"为角色 {role.RoleCode} 分配权限 {permission.PermissionCode}。"
            });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            _dbContext.Entry(rolePermission).State = EntityState.Detached;
            _dbContext.Entry(auditLog).State = EntityState.Detached;

            throw new InvalidOperationException("角色已拥有该权限。");
        }

        return new RolePermissionDto
        {
            RoleId = roleId,
            PermissionId = permission.Id,
            PermissionCode = permission.PermissionCode,
            PermissionName = permission.PermissionName,
            ModuleCode = permission.ModuleCode,
            IsPermissionEnabled = permission.IsEnabled,
            CreatedAt = now
        };
    }

    public async Task RevokeRolePermissionAsync(
        long operatorUserId,
        long roleId,
        long permissionId,
        CancellationToken cancellationToken = default)
    {
        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.RolePermissionRevoke,
            AuditLogCodes.ResourceTypes.Role,
            roleId.ToString(),
            "无权撤销角色权限，已拒绝。",
            cancellationToken);

        var rolePermission = await _dbContext.RolePermissions
            .SingleOrDefaultAsync(
                x => x.RoleId == roleId && x.PermissionId == permissionId,
                cancellationToken);

        if (rolePermission is null)
        {
            throw new KeyNotFoundException("角色未分配该权限。");
        }

        var roleCode = await _dbContext.Roles
            .AsNoTracking()
            .Where(x => x.Id == roleId)
            .Select(x => x.RoleCode)
            .SingleAsync(cancellationToken);

        var permissionCode = await _dbContext.Permissions
            .AsNoTracking()
            .Where(x => x.Id == permissionId)
            .Select(x => x.PermissionCode)
            .SingleAsync(cancellationToken);

        _dbContext.RolePermissions.Remove(rolePermission);

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = AuditLogCodes.Actions.RolePermissionRevoke,
                ResourceType = AuditLogCodes.ResourceTypes.Role,
                ResourceId = roleCode,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"撤销角色 {roleCode} 的权限 {permissionCode}。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserRoleDto>> GetUserRolesAsync(
        long operatorUserId,
        long userId,
        CancellationToken cancellationToken = default)
    {
        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.RbacQuery,
            AuditLogCodes.ResourceTypes.User,
            userId.ToString(),
            "无权查询用户后台角色，已拒绝。",
            cancellationToken);

        var userExists = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(x => x.Id == userId, cancellationToken);

        if (!userExists)
        {
            throw new KeyNotFoundException("用户不存在。");
        }

        var items = await (
                from userRole in _dbContext.UserRoles.AsNoTracking()
                join role in _dbContext.Roles.AsNoTracking()
                    on userRole.RoleId equals role.Id
                where userRole.UserId == userId
                orderby role.RoleCode
                select new UserRoleDto
                {
                    UserId = userRole.UserId,
                    RoleId = userRole.RoleId,
                    RoleCode = role.RoleCode,
                    RoleName = role.RoleName,
                    RoleStatus = role.IsEnabled,
                    AssignedByUserId = userRole.AssignedByUserId,
                    AssignedAt = userRole.AssignedAt
                })
            .ToListAsync(cancellationToken);

        return items;
    }

    public async Task<UserRoleDto> AssignUserRoleAsync(
        long operatorUserId,
        long userId,
        AssignUserRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.UserRoleAssign,
            AuditLogCodes.ResourceTypes.User,
            userId.ToString(),
            "无权分配用户后台角色，已拒绝。",
            cancellationToken);

        if (request.RoleId <= 0)
        {
            throw new ArgumentException("角色 ID 无效。");
        }

        var userExists = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(x => x.Id == userId, cancellationToken);

        if (!userExists)
        {
            throw new KeyNotFoundException("用户不存在。");
        }

        var role = await _dbContext.Roles
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.RoleId, cancellationToken);

        if (role is null)
        {
            throw new KeyNotFoundException("角色不存在。");
        }

        var exists = await _dbContext.UserRoles
            .AsNoTracking()
            .AnyAsync(
                x => x.UserId == userId && x.RoleId == role.Id,
                cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException("用户已分配该角色。");
        }

        var now = DateTime.UtcNow;
        var userRole = new UserRole
        {
            UserId = userId,
            RoleId = role.Id,
            AssignedByUserId = operatorUserId,
            AssignedAt = now
        };

        _dbContext.UserRoles.Add(userRole);

        var auditLog = _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = AuditLogCodes.Actions.UserRoleAssign,
                ResourceType = AuditLogCodes.ResourceTypes.User,
                ResourceId = userId.ToString(),
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"为用户 {userId} 分配后台角色 {role.RoleCode}。"
            });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            _dbContext.Entry(userRole).State = EntityState.Detached;
            _dbContext.Entry(auditLog).State = EntityState.Detached;

            throw new InvalidOperationException("用户已分配该角色。");
        }

        return new UserRoleDto
        {
            UserId = userId,
            RoleId = role.Id,
            RoleCode = role.RoleCode,
            RoleName = role.RoleName,
            RoleStatus = role.IsEnabled,
            AssignedByUserId = operatorUserId,
            AssignedAt = now
        };
    }

    public async Task RevokeUserRoleAsync(
        long operatorUserId,
        long userId,
        long roleId,
        CancellationToken cancellationToken = default)
    {
        await EnsureRbacManagerAsync(
            operatorUserId,
            AuditLogCodes.Actions.UserRoleRevoke,
            AuditLogCodes.ResourceTypes.User,
            userId.ToString(),
            "无权撤销用户后台角色，已拒绝。",
            cancellationToken);

        var userRole = await _dbContext.UserRoles
            .SingleOrDefaultAsync(
                x => x.UserId == userId && x.RoleId == roleId,
                cancellationToken);

        if (userRole is null)
        {
            throw new KeyNotFoundException("用户未分配该角色。");
        }

        var roleCode = await _dbContext.Roles
            .AsNoTracking()
            .Where(x => x.Id == roleId)
            .Select(x => x.RoleCode)
            .SingleAsync(cancellationToken);

        _dbContext.UserRoles.Remove(userRole);

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = AuditLogCodes.Actions.UserRoleRevoke,
                ResourceType = AuditLogCodes.ResourceTypes.User,
                ResourceId = userId.ToString(),
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"撤销用户 {userId} 的后台角色 {roleCode}。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<MyPermissionsDto> GetMyPermissionsAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            userId,
            cancellationToken);

        var permissionCodes = await (
                from userRole in _dbContext.UserRoles.AsNoTracking()
                join role in _dbContext.Roles.AsNoTracking()
                    on userRole.RoleId equals role.Id
                join rolePermission in _dbContext.RolePermissions.AsNoTracking()
                    on role.Id equals rolePermission.RoleId
                join permission in _dbContext.Permissions.AsNoTracking()
                    on rolePermission.PermissionId equals permission.Id
                where userRole.UserId == userId
                      && role.IsEnabled == BackendRoleStatus.Enabled
                      && permission.IsEnabled
                select permission.PermissionCode)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(cancellationToken);

        var roleCodes = await (
                from userRole in _dbContext.UserRoles.AsNoTracking()
                join role in _dbContext.Roles.AsNoTracking()
                    on userRole.RoleId equals role.Id
                where userRole.UserId == userId
                      && role.IsEnabled == BackendRoleStatus.Enabled
                select role.RoleCode)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(cancellationToken);

        return new MyPermissionsDto
        {
            PermissionCodes = permissionCodes,
            RoleCodes = roleCodes
        };
    }

    private async Task EnsureRbacManagerAsync(
        long operatorUserId,
        string actionCode,
        string resourceType,
        string? resourceId,
        string denialSummary,
        CancellationToken cancellationToken)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            operatorUserId,
            cancellationToken);

        var authorized = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            operatorUserId,
            PlatformPermissionCodes.RbacManage,
            cancellationToken);

        if (!authorized)
        {
            await RecordFailureAsync(
                operatorUserId,
                actionCode,
                resourceType,
                resourceId,
                denialSummary,
                cancellationToken);

            throw new UnauthorizedAccessException("无权管理后台角色与权限。");
        }
    }

    private Task RecordFailureAsync(
        long operatorUserId,
        string actionCode,
        string resourceType,
        string? resourceId,
        string summary,
        CancellationToken cancellationToken)
    {
        return _auditLogWriter.WriteAsync(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.NormalUser,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = actionCode,
                ResourceType = resourceType,
                ResourceId = resourceId,
                ActionResult = AuditActionResult.Failure,
                ActionSummary = summary
            },
            cancellationToken);
    }

    private static RoleDto MapRole(Role entity)
    {
        return new RoleDto
        {
            Id = entity.Id,
            RoleCode = entity.RoleCode,
            RoleName = entity.RoleName,
            Description = entity.Description,
            IsSystem = entity.IsSystem,
            IsEnabled = entity.IsEnabled,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            RowVersion = entity.RowVersion
        };
    }

    private static PermissionDto MapPermission(Permission entity)
    {
        return new PermissionDto
        {
            Id = entity.Id,
            PermissionCode = entity.PermissionCode,
            PermissionName = entity.PermissionName,
            ModuleCode = entity.ModuleCode,
            Description = entity.Description,
            IsEnabled = entity.IsEnabled,
            CreatedAt = entity.CreatedAt
        };
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlException
               && sqlException.Number is 2601 or 2627;
    }
}
