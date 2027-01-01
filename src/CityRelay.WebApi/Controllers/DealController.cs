using CityRelay.Application.Deals;
using CityRelay.Application.Deals.Models;
using CityRelay.Domain.Enums;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 撮合成交记录接口（DB08）。
/// </summary>
[ApiController]
[Route("api/deals")]
public sealed class DealController : CityRelayControllerBase
{
    private readonly IFreightDealService _dealService;
    private readonly CurrentUserContext _currentUser;

    public DealController(
        IFreightDealService dealService,
        CurrentUserContext currentUser)
    {
        _dealService = dealService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 查询成交详情。
    /// </summary>
    [HttpGet("{dealId:long}")]
    public async Task<ActionResult<FreightDealDto>> Get(
        long dealId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _dealService.GetAsync(
                userId,
                dealId,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 查询当前用户的成交列表（作为货主或作为司机参与）。
    /// </summary>
    [HttpGet("mine")]
    public async Task<ActionResult<MyDealPageDto>> GetMine(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] FreightDealStatus? dealStatus = null,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _dealService.GetMyDealsAsync(
                userId,
                pageIndex,
                pageSize,
                dealStatus,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 按货源查询成交记录。
    /// </summary>
    [HttpGet("by-freight/{freightId:long}")]
    public async Task<ActionResult<IReadOnlyList<FreightDealDto>>>
        GetByFreight(
            long freightId,
            CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _dealService.GetByFreightAsync(
                userId,
                freightId,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 查询成交历史记录。
    /// </summary>
    [HttpGet("{dealId:long}/records")]
    public async Task<ActionResult<IReadOnlyList<FreightDealRecordDto>>>
        GetRecords(
            long dealId,
            CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _dealService.GetRecordsAsync(
                userId,
                dealId,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 货源发布人或成交司机申请解除成交。
    /// </summary>
    [HttpPost("{dealId:long}/close-request")]
    public async Task<ActionResult<FreightDealDto>> RequestClose(
        long dealId,
        [FromBody] RequestDealCloseRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _dealService.RequestCloseAsync(
                userId,
                dealId,
                request,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 平台后台管理员确认解除成交。
    /// </summary>
    [HttpPost("{dealId:long}/close-confirm")]
    public async Task<ActionResult<FreightDealDto>> ConfirmClose(
        long dealId,
        [FromBody] ConfirmDealCloseRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _dealService.ConfirmCloseAsync(
                userId,
                dealId,
                request,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 平台后台管理员拒绝解除成交。
    /// </summary>
    [HttpPost("{dealId:long}/close-reject")]
    public async Task<ActionResult<FreightDealDto>> RejectClose(
        long dealId,
        [FromBody] RejectDealCloseRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _dealService.RejectCloseAsync(
                userId,
                dealId,
                request,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 平台后台管理员取消成交。
    /// </summary>
    [HttpPost("{dealId:long}/cancel")]
    public async Task<ActionResult<FreightDealDto>> Cancel(
        long dealId,
        [FromBody] CancelDealRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _dealService.CancelAsync(
                userId,
                dealId,
                request,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 查询成交解除人工审核开关状态与待审核数量。要求操作人持有 DEAL_MANAGE 权限。
    /// </summary>
    [HttpGet("close-review/toggle")]
    public async Task<ActionResult<DealCloseAuditToggleStateDto>> GetCloseReviewToggle(
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _dealService.GetCloseReviewToggleStateAsync(
                userId,
                cancellationToken));
    }

    /// <summary>
    /// 一键自动确认全部待审核成交解除申请。
    /// 仅当人工审核开关未启用时允许执行。要求操作人持有 DEAL_MANAGE 权限。
    /// </summary>
    [HttpPost("close-review/auto-confirm-pending")]
    public async Task<ActionResult<AutoConfirmPendingDealsResultDto>> AutoConfirmPendingClose(
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _dealService.AutoConfirmPendingCloseAsync(
                userId,
                cancellationToken));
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
