using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Security;

/// <summary>
/// 平台后台角色与权限判定（RBAC）。
/// </summary>
/// <remarks>
/// 后台操作授权口径：
/// 1. 操作人账户存在且状态正常；
/// 2. 持有启用状态的后台角色；
/// 3. 该角色通过 RolePermissions 关联到启用状态且编码匹配的 Permission；
/// 4. 目标资源符合业务访问条件（由各业务服务自行校验）。
/// 角色编码统一引用 <see cref="PlatformRoleCodes"/>，权限编码统一引用
/// <see cref="PlatformPermissionCodes"/>。
/// </remarks>
internal static class PlatformRoleAuthorization
{
    /// <summary>
    /// 校验操作人账户存在且状态正常。
    /// </summary>
    public static async Task EnsureActiveOperatorAsync(
        CityRelayDbContext dbContext,
        long userId,
        CancellationToken cancellationToken)
    {
        var status = await dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => (UserStatus?)x.UserStatus)
            .SingleOrDefaultAsync(cancellationToken);

        if (status is null)
        {
            throw new KeyNotFoundException("操作人不存在。");
        }

        if (status != UserStatus.Normal)
        {
            throw new InvalidOperationException("操作人账户不可用。");
        }
    }

    /// <summary>
    /// 判断用户是否通过任一启用后台角色获得指定权限。
    /// 账户状态不在此方法内校验，调用方应先执行
    /// <see cref="EnsureActiveOperatorAsync"/>。
    /// </summary>
    public static async Task<bool> HasPermissionAsync(
        CityRelayDbContext dbContext,
        long userId,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(permissionCode))
        {
            return false;
        }

        return await (
                from userRole in dbContext.UserRoles.AsNoTracking()
                join role in dbContext.Roles.AsNoTracking()
                    on userRole.RoleId equals role.Id
                join rolePermission in dbContext.RolePermissions.AsNoTracking()
                    on role.Id equals rolePermission.RoleId
                join permission in dbContext.Permissions.AsNoTracking()
                    on rolePermission.PermissionId equals permission.Id
                where userRole.UserId == userId
                      && role.IsEnabled == BackendRoleStatus.Enabled
                      && permission.IsEnabled
                      && permission.PermissionCode == permissionCode
                select permission.Id)
            .AnyAsync(cancellationToken);
    }

    /// <summary>
    /// 判断用户是否通过任一启用后台角色获得至少一个启用权限。
    /// 用于后台专用登录入口的前置校验：无任何启用权限的账号不得进入后台。
    /// 账户状态不在此方法内校验，调用方应先执行
    /// <see cref="EnsureActiveOperatorAsync"/> 或等价校验。
    /// </summary>
    public static async Task<bool> HasAnyPermissionAsync(
        CityRelayDbContext dbContext,
        long userId,
        CancellationToken cancellationToken)
    {
        return await (
                from userRole in dbContext.UserRoles.AsNoTracking()
                join role in dbContext.Roles.AsNoTracking()
                    on userRole.RoleId equals role.Id
                join rolePermission in dbContext.RolePermissions.AsNoTracking()
                    on role.Id equals rolePermission.RoleId
                join permission in dbContext.Permissions.AsNoTracking()
                    on rolePermission.PermissionId equals permission.Id
                where userRole.UserId == userId
                      && role.IsEnabled == BackendRoleStatus.Enabled
                      && permission.IsEnabled
                select permission.Id)
            .AnyAsync(cancellationToken);
    }

    /// <summary>
    /// 判断用户是否持有启用的平台管理员角色。
    /// 仅用于「平台管理员角色 + 权限码」双重约束的少数后台动作（如删除他人文件）。
    /// </summary>
    public static async Task<bool> IsPlatformAdminAsync(
        CityRelayDbContext dbContext,
        long userId,
        CancellationToken cancellationToken)
    {
        var roleIds = await dbContext.UserRoles
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => x.RoleId)
            .ToListAsync(cancellationToken);

        if (roleIds.Count == 0)
        {
            return false;
        }

        return await dbContext.Roles
            .AsNoTracking()
            .AnyAsync(
                x => roleIds.Contains(x.Id)
                     && x.IsEnabled == BackendRoleStatus.Enabled
                     && x.RoleCode == PlatformRoleCodes.PlatformAdmin,
                cancellationToken);
    }
}
