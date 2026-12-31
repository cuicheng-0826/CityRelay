using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 货源资料审核接口（DB06）。
/// </summary>
[ApiController]
[Route("api/freight-audits")]
public sealed class FreightAuditController : CityRelayControllerBase
{
    private readonly IFreightAuditService _auditService;
    private readonly CurrentUserContext _currentUser;

    public FreightAuditController(
        IFreightAuditService auditService,
        CurrentUserContext currentUser)
    {
        _auditService = auditService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 提交货源审核。
    /// </summary>
    [HttpPost("{freightId:long}/submit")]
    public async Task<ActionResult> Submit(
        long freightId,
        [FromBody] SubmitFreightAuditRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _auditService.SubmitAsync(
                userId,
                freightId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 审核通过货源。货源进入招募中。
    /// </summary>
    [HttpPost("{freightId:long}/approve")]
    public async Task<ActionResult> Approve(
        long freightId,
        [FromBody] ReviewFreightRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _auditService.ApproveAsync(
                userId,
                freightId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 审核拒绝货源，必须填写审核意见。
    /// </summary>
    [HttpPost("{freightId:long}/reject")]
    public async Task<ActionResult> Reject(
        long freightId,
        [FromBody] ReviewFreightRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _auditService.RejectAsync(
                userId,
                freightId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询待审核货源分页列表。要求操作人持有 FREIGHT_AUDIT 权限。
    /// </summary>
    [HttpGet("pending")]
    public async Task<ActionResult<FreightAuditPageDto>> GetPending(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var auditorUserId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _auditService.GetPendingAuditsAsync(
                auditorUserId,
                pageIndex,
                pageSize,
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 查询本人货源的审核历史。
    /// </summary>
    [HttpGet("{freightId:long}/history")]
    public async Task<ActionResult<IReadOnlyList<FreightAuditRecordDto>>>
        GetHistory(
            long freightId,
            CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _auditService.GetAuditHistoryAsync(
            userId,
            freightId,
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
