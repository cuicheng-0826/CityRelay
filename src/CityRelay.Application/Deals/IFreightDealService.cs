using CityRelay.Application.Deals.Models;
using CityRelay.Domain.Enums;

namespace CityRelay.Application.Deals;

/// <summary>
/// 撮合成交记录服务。
/// </summary>
public interface IFreightDealService
{
    /// <summary>
    /// 查询成交详情。
    /// </summary>
    Task<FreightDealDto> GetAsync(
        long requesterUserId,
        long dealId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 按货源查询成交记录。
    /// </summary>
    Task<IReadOnlyList<FreightDealDto>> GetByFreightAsync(
        long requesterUserId,
        long freightId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询成交历史记录，按序号升序返回。
    /// </summary>
    Task<IReadOnlyList<FreightDealRecordDto>> GetRecordsAsync(
        long requesterUserId,
        long dealId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 货源发布人或成交司机申请解除成交。
    /// </summary>
    Task<FreightDealDto> RequestCloseAsync(
        long requesterUserId,
        long dealId,
        RequestDealCloseRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 平台后台管理员确认解除成交。
    /// </summary>
    Task<FreightDealDto> ConfirmCloseAsync(
        long adminUserId,
        long dealId,
        ConfirmDealCloseRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 平台后台管理员拒绝解除成交。
    /// </summary>
    Task<FreightDealDto> RejectCloseAsync(
        long adminUserId,
        long dealId,
        RejectDealCloseRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 平台后台管理员取消成交。
    /// </summary>
    Task<FreightDealDto> CancelAsync(
        long adminUserId,
        long dealId,
        CancelDealRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询当前用户的成交列表（作为货主或作为司机参与），按成交时间倒序分页。
    /// </summary>
    Task<MyDealPageDto> GetMyDealsAsync(
        long requesterUserId,
        int pageIndex,
        int pageSize,
        FreightDealStatus? dealStatus = null,
        CancellationToken cancellationToken = default);

    Task<DealCloseAuditToggleStateDto> GetCloseReviewToggleStateAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 一键自动确认全部待审核成交解除申请（仅人工审核开关未启用时允许）。
    /// </summary>
    Task<AutoConfirmPendingDealsResultDto> AutoConfirmPendingCloseAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default);
}
