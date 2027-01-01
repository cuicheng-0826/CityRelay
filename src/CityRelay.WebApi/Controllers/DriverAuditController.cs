using CityRelay.Application.Drivers;
using CityRelay.Application.Drivers.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 司机资料审核接口（DB04，供平台后台审核人员使用）。
/// </summary>
[ApiController]
[Route("api/driver-audits")]
public sealed class DriverAuditController : CityRelayControllerBase
{
    private readonly IDriverAuditService _driverAuditService;
    private readonly CurrentUserContext _currentUser;

    public DriverAuditController(
        IDriverAuditService driverAuditService,
        CurrentUserContext currentUser)
    {
        _driverAuditService = driverAuditService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 提交司机资料审核。仅未提交或已拒绝状态允许提交。
    /// </summary>
    [HttpPost("{driverId:long}/submit")]
    public async Task<ActionResult> Submit(
        long driverId,
        [FromBody] SubmitDriverAuditRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _driverAuditService.SubmitAsync(
                userId,
                driverId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询本人司机档案的审核历史。
    /// </summary>
    [HttpGet("{driverId:long}/history")]
    public async Task<ActionResult<DriverAuditHistoryDto>> GetHistory(
        long driverId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _driverAuditService.GetHistoryAsync(
            userId,
            driverId,
            cancellationToken);

        if (result is null)
        {
            return NotFound(new { message = "司机档案不存在或无权操作。" });
        }

        return Ok(result);
    }

    /// <summary>
    /// 分页查询待审核司机。要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    [HttpGet("pending")]
    public async Task<ActionResult<PendingDriverAuditPageDto>> GetPending(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _driverAuditService.GetPendingPageAsync(
                auditorUserId,
                pageNumber,
                pageSize,
                cancellationToken));
    }

    /// <summary>
    /// 审核通过司机资料。
    /// </summary>
    [HttpPost("{driverId:long}/approve")]
    public async Task<ActionResult> Approve(
        long driverId,
        [FromBody] ReviewDriverRequest request,
        CancellationToken cancellationToken)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _driverAuditService.ApproveAsync(
                auditorUserId,
                driverId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 审核拒绝司机资料。必须填写审核意见。
    /// </summary>
    [HttpPost("{driverId:long}/reject")]
    public async Task<ActionResult> Reject(
        long driverId,
        [FromBody] ReviewDriverRequest request,
        CancellationToken cancellationToken)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _driverAuditService.RejectAsync(
                auditorUserId,
                driverId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询司机档案人工审核开关状态。要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    [HttpGet("toggle")]
    public async Task<ActionResult<DriverAuditToggleStateDto>> GetToggle(
        CancellationToken cancellationToken)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _driverAuditService.GetToggleStateAsync(
                auditorUserId,
                cancellationToken));
    }

    /// <summary>
    /// 一键自动通过全部存量待审核司机档案。
    /// 仅当人工审核开关未启用时允许执行。要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    [HttpPost("auto-approve-pending")]
    public async Task<ActionResult<AutoApprovePendingResultDto>> AutoApprovePending(
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _driverAuditService.AutoApprovePendingAsync(
                operatorUserId,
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
