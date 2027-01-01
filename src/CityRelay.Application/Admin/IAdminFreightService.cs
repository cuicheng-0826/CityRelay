using CityRelay.Domain.Enums;

namespace CityRelay.Application.Admin;

/// <summary>
/// 平台后台货源管理服务（后台写操作）。
/// 后台仅支持上架（含恢复上架）与下架；要求操作人账户正常且同时具备
/// PLATFORM_ADMIN 角色与 FREIGHT_AUDIT 权限。
/// 状态变更、上架历史与审计日志在同一事务提交。
/// </summary>
public interface IAdminFreightService
{
    /// <summary>
    /// 后台变更货源业务状态：仅支持上架（<see cref="FreightStatus.Recruiting"/>，含从暂停恢复）
    /// 与下架（<see cref="FreightStatus.Offline"/>）。
    /// 请求须携带并发令牌 <paramref name="rowVersion"/>；目标状态与当前状态一致时幂等返回成功。
    /// </summary>
    Task ChangeStatusAsync(
        long operatorUserId,
        long freightId,
        FreightStatus targetStatus,
        byte[] rowVersion,
        CancellationToken cancellationToken = default);
}
