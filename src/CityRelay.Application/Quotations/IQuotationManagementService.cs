using CityRelay.Application.Quotations.Models;

namespace CityRelay.Application.Quotations;

/// <summary>
/// 报价与议价管理服务。
/// </summary>
public interface IQuotationManagementService
{
    /// <summary>
    /// 司机提交报价。
    /// </summary>
    Task<QuotationDto> SubmitAsync(
        long driverUserId,
        SubmitQuotationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 司机修改报价金额（状态保持待货主确认）。
    /// </summary>
    Task<QuotationDto> ModifyAmountAsync(
        long driverUserId,
        long quotationId,
        ModifyQuotationAmountRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 货主发起议价并提出议价金额。
    /// </summary>
    Task<QuotationDto> ProposeNegotiationAsync(
        long shipperUserId,
        long quotationId,
        ProposeNegotiationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 司机提出新的报价金额（状态保持议价中）。
    /// </summary>
    Task<QuotationDto> CounterOfferAsync(
        long driverUserId,
        long quotationId,
        CounterOfferRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 司机接受货主当前提出的议价金额。
    /// </summary>
    Task<QuotationDto> AcceptShipperProposalAsync(
        long driverUserId,
        long quotationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 货主接受报价。
    /// </summary>
    Task<QuotationDto> AcceptAsync(
        long shipperUserId,
        long quotationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 货主拒绝报价。
    /// </summary>
    Task<QuotationDto> RejectAsync(
        long shipperUserId,
        long quotationId,
        RejectQuotationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 司机撤回报价。
    /// </summary>
    Task<QuotationDto> WithdrawAsync(
        long driverUserId,
        long quotationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询报价详情。
    /// </summary>
    Task<QuotationDto> GetAsync(
        long requesterUserId,
        long quotationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询某货源收到的报价列表。
    /// </summary>
    Task<IReadOnlyList<QuotationDto>> GetByFreightAsync(
        long requesterUserId,
        long freightId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询当前用户全部司机档案的报价分页列表（含货源摘要与最新议价提示）。
    /// </summary>
    Task<MyQuotationPageDto> GetMyQuotationsAsync(
        long requesterUserId,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);
}
