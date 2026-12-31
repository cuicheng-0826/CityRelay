using CityRelay.Domain.Enums;

namespace CityRelay.Application.Admin;

/// <summary>
/// 平台后台用户账户管理服务（后台写操作）。
/// 账户状态变更要求操作人账户状态正常且持有 RBAC_MANAGE 权限；
/// 状态变更与审计日志在同一事务提交。
/// </summary>
public interface IAdminUserService
{
    /// <summary>
    /// 后台变更用户账户状态：支持禁用、恢复正常与代用户注销（不可逆）。
    /// 请求须携带并发令牌 <paramref name="rowVersion"/>；已注销账户不可变更，不能禁用或注销当前登录账户。
    /// 禁用与注销均撤销目标用户全部未撤销会话；注销保留登录身份绑定。
    /// </summary>
    Task ChangeUserStatusAsync(
        long operatorUserId,
        long targetUserId,
        UserStatus targetStatus,
        byte[] rowVersion,
        CancellationToken cancellationToken = default);
}
