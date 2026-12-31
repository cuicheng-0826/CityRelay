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
    /// 后台变更用户账户状态：仅支持对「正常」账户执行禁用、对「禁用」账户执行恢复正常。
    /// 请求须携带并发令牌 <paramref name="rowVersion"/>；已注销账户不可变更，不能禁用当前登录账户。
    /// </summary>
    Task ChangeUserStatusAsync(
        long operatorUserId,
        long targetUserId,
        UserStatus targetStatus,
        byte[] rowVersion,
        CancellationToken cancellationToken = default);
}
