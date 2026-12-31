using CityRelay.Application.Common;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Permissions;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Rbac;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.IntegrationTests.Rbac;

/// <summary>
/// RBAC 集成测试共享辅助方法。
/// </summary>
internal static class RbacTestHelper
{
    public static Task SeedAsync(
        CityRelayDbContext dbContext,
        IRequestContext? requestContext = null,
        IEnumerable<long>? bootstrapAdminUserIds = null)
    {
        return RbacSeeder.SeedAsync(
            dbContext,
            requestContext ?? new TestRequestContext(),
            bootstrapAdminUserIds);
    }

    public static Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname = "RBAC测试用户",
        UserStatus status = UserStatus.Normal)
    {
        return FreightTestHelper.CreateUserAsync(dbContext, nickname, status);
    }

    /// <summary>
    /// 创建持有默认启用平台管理员角色的用户。
    /// </summary>
    public static async Task<long> CreateAdminAsync(
        CityRelayDbContext dbContext,
        string nickname = "平台管理员",
        UserStatus status = UserStatus.Normal)
    {
        await SeedAsync(dbContext);
        var userId = await CreateUserAsync(dbContext, nickname, status);
        await AssignRoleToUserAsync(dbContext, userId, PlatformRoleCodes.PlatformAdmin);
        return userId;
    }

    /// <summary>
    /// 创建持有默认启用平台审核员角色的用户。
    /// </summary>
    public static async Task<long> CreateAuditorAsync(
        CityRelayDbContext dbContext,
        string nickname = "平台审核员",
        UserStatus status = UserStatus.Normal)
    {
        await SeedAsync(dbContext);
        var userId = await CreateUserAsync(dbContext, nickname, status);
        await AssignRoleToUserAsync(dbContext, userId, PlatformRoleCodes.PlatformAuditor);
        return userId;
    }

    /// <summary>
    /// 确保默认角色与权限已种子，并把指定角色分配给用户。
    /// enabled=false 时把该角色置为禁用后再分配（用于验证禁用角色不参与权限判定）。
    /// </summary>
    public static async Task AssignRoleAsync(
        CityRelayDbContext dbContext,
        long userId,
        string roleCode,
        bool enabled = true)
    {
        await SeedAsync(dbContext);

        var role = await dbContext.Roles
            .SingleAsync(x => x.RoleCode == roleCode);

        var targetStatus = enabled
            ? BackendRoleStatus.Enabled
            : BackendRoleStatus.Disabled;

        if (role.IsEnabled != targetStatus)
        {
            role.IsEnabled = targetStatus;
            role.UpdatedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();
        }

        await AssignRoleToUserAsync(dbContext, userId, roleCode);
    }

    public static AuditLogWriter CreateAuditWriter(
        CityRelayDbContext dbContext,
        IRequestContext? requestContext = null)
    {
        return new AuditLogWriter(
            dbContext,
            requestContext ?? new TestRequestContext());
    }

    private static async Task AssignRoleToUserAsync(
        CityRelayDbContext dbContext,
        long userId,
        string roleCode)
    {
        var roleId = await dbContext.Roles
            .AsNoTracking()
            .Where(x => x.RoleCode == roleCode)
            .Select(x => x.Id)
            .SingleAsync();

        var exists = await dbContext.UserRoles
            .AnyAsync(x => x.UserId == userId && x.RoleId == roleId);

        if (exists)
        {
            return;
        }

        dbContext.UserRoles.Add(
            new UserRole
            {
                UserId = userId,
                RoleId = roleId,
                AssignedAt = DateTime.UtcNow
            });

        await dbContext.SaveChangesAsync();
    }
}
