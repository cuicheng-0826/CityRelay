using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Enums;

namespace CityRelay.Application.Freights;

/// <summary>
/// 货源资料审核服务。
/// </summary>
public interface IFreightAuditService
{
    /// <summary>
    /// 提交货源审核。
    /// </summary>
    Task SubmitAsync(
        long publisherUserId,
        long freightId,
        SubmitFreightAuditRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 审核通过货源。
    /// </summary>
    Task ApproveAsync(
        long auditorUserId,
        long freightId,
        ReviewFreightRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 审核拒绝货源。
    /// </summary>
    Task RejectAsync(
        long auditorUserId,
        long freightId,
        ReviewFreightRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询待审核货源分页列表。要求操作人持有 FREIGHT_AUDIT 权限。
    /// </summary>
    Task<FreightAuditPageDto> GetPendingAuditsAsync(
        long auditorUserId,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询货源审核历史。
    /// </summary>
    Task<IReadOnlyList<FreightAuditRecordDto>> GetAuditHistoryAsync(
        long publisherUserId,
        long freightId,
        CancellationToken cancellationToken = default);
}
