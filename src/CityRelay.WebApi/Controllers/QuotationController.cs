using CityRelay.Application.Quotations;
using CityRelay.Application.Quotations.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 报价与议价接口（DB07）。
/// </summary>
[ApiController]
[Route("api/quotations")]
public sealed class QuotationController : CityRelayControllerBase
{
    private readonly IQuotationManagementService _quotationService;
    private readonly IQuotationRecordService _recordService;
    private readonly CurrentUserContext _currentUser;

    public QuotationController(
        IQuotationManagementService quotationService,
        IQuotationRecordService recordService,
        CurrentUserContext currentUser)
    {
        _quotationService = quotationService;
        _recordService = recordService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 司机提交报价。
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<QuotationDto>> Submit(
        [FromBody] SubmitQuotationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _quotationService.SubmitAsync(
                userId,
                request,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 司机修改报价金额。
    /// </summary>
    [HttpPost("{quotationId:long}/amount")]
    public async Task<ActionResult<QuotationDto>> ModifyAmount(
        long quotationId,
        [FromBody] ModifyQuotationAmountRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _quotationService.ModifyAmountAsync(
                userId,
                quotationId,
                request,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 货主发起议价。
    /// </summary>
    [HttpPost("{quotationId:long}/negotiation")]
    public async Task<ActionResult<QuotationDto>> ProposeNegotiation(
        long quotationId,
        [FromBody] ProposeNegotiationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _quotationService.ProposeNegotiationAsync(
                userId,
                quotationId,
                request,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 司机提出新的报价金额。
    /// </summary>
    [HttpPost("{quotationId:long}/counter-offer")]
    public async Task<ActionResult<QuotationDto>> CounterOffer(
        long quotationId,
        [FromBody] CounterOfferRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _quotationService.CounterOfferAsync(
                userId,
                quotationId,
                request,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 司机接受货主当前提出的议价金额。
    /// </summary>
    [HttpPost("{quotationId:long}/accept-shipper-proposal")]
    public async Task<ActionResult<QuotationDto>> AcceptShipperProposal(
        long quotationId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _quotationService.AcceptShipperProposalAsync(
                userId,
                quotationId,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 货主接受报价。
    /// </summary>
    [HttpPost("{quotationId:long}/accept")]
    public async Task<ActionResult<QuotationDto>> Accept(
        long quotationId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _quotationService.AcceptAsync(
                userId,
                quotationId,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 货主拒绝报价。
    /// </summary>
    [HttpPost("{quotationId:long}/reject")]
    public async Task<ActionResult<QuotationDto>> Reject(
        long quotationId,
        [FromBody] RejectQuotationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _quotationService.RejectAsync(
                userId,
                quotationId,
                request,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 司机撤回报价。
    /// </summary>
    [HttpPost("{quotationId:long}/withdraw")]
    public async Task<ActionResult<QuotationDto>> Withdraw(
        long quotationId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _quotationService.WithdrawAsync(
                userId,
                quotationId,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 查询报价详情。
    /// </summary>
    [HttpGet("{quotationId:long}")]
    public async Task<ActionResult<QuotationDto>> Get(
        long quotationId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _quotationService.GetAsync(
                userId,
                quotationId,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 查询某货源收到的报价列表。
    /// </summary>
    [HttpGet("by-freight/{freightId:long}")]
    public async Task<ActionResult<IReadOnlyList<QuotationDto>>>
        GetByFreight(
            long freightId,
            CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _quotationService.GetByFreightAsync(
                userId,
                freightId,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 查询当前用户全部司机档案的报价分页列表（含货源摘要）。
    /// </summary>
    [HttpGet("mine")]
    public async Task<ActionResult<MyQuotationPageDto>> GetMine(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _quotationService.GetMyQuotationsAsync(
                userId,
                pageIndex,
                pageSize,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 查询报价历史记录。
    /// </summary>
    [HttpGet("{quotationId:long}/history")]
    public async Task<ActionResult<IReadOnlyList<QuotationRecordDto>>>
        GetHistory(
            long quotationId,
            CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _recordService.GetHistoryAsync(
            userId,
            quotationId,
            cancellationToken);

        return Ok(result);
    }

    private long RequireUserId()
    {
        var userId = _currentUser.UserId;

        if (userId is null)
        {
            throw new InvalidOperationException("调用者身份无效。");
        }

        return userId.Value;
    }
}
