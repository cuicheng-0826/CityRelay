using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Security;

/// <summary>
/// 平台后台角色判定。
/// </summary>
/// <remarks>
/// 后台完整 RBAC 尚未落地；文件与系统配置等后台能力
/// 以「用户状态正常 + 持有已启用的平台后台角色」作为最小权限口径。
/// 角色编码统一引用 <see cref="PlatformRoleCodes"/> 常量。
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
    /// 判断用户是否持有任一指定且已启用的平台后台角色。
    /// </summary>
    public static async Task<bool> HasAnyRoleAsync(
        CityRelayDbContext dbContext,
        long userId,
        CancellationToken cancellationToken,
        params string[] roleCodes)
    {
        if (roleCodes.Length == 0)
        {
            return false;
        }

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
                     && roleCodes.Contains(x.RoleCode),
                cancellationToken);
    }

    /// <summary>
    /// 是否为已启用的平台管理员。
    /// </summary>
    public static Task<bool> IsPlatformAdminAsync(
        CityRelayDbContext dbContext,
        long userId,
        CancellationToken cancellationToken)
    {
        return HasAnyRoleAsync(
            dbContext,
            userId,
            cancellationToken,
            PlatformRoleCodes.PlatformAdmin);
    }

    /// <summary>
    /// 是否为已启用的平台管理员或平台审核员。
    /// </summary>
    public static Task<bool> IsPlatformBackendAsync(
        CityRelayDbContext dbContext,
        long userId,
        CancellationToken cancellationToken)
    {
        return HasAnyRoleAsync(
            dbContext,
            userId,
            cancellationToken,
            PlatformRoleCodes.PlatformAdmin,
            PlatformRoleCodes.PlatformAuditor);
    }
}
