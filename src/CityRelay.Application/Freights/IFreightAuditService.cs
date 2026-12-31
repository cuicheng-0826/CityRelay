using CityRelay.Application.Freights.Models;

namespace CityRelay.Application.Freights;

/// <summary>
/// 货源上架与审核历史服务。
/// 取消管理员审核后仅保留历史记录查询。
/// </summary>
public interface IFreightAuditService
{
    /// <summary>
    /// 查询货源上架与审核历史。
    /// </summary>
    Task<IReadOnlyList<FreightAuditRecordDto>> GetAuditHistoryAsync(
        long publisherUserId,
        long freightId,
        CancellationToken cancellationToken = default);
}
