using CityRelay.Application.Vehicles;
using CityRelay.Application.Vehicles.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 车辆资料审核接口（DB05，供平台后台审核人员使用）。
/// </summary>
[ApiController]
[Route("api/vehicle-audits")]
public sealed class VehicleAuditController : CityRelayControllerBase
{
    private readonly IVehicleAuditService _vehicleAuditService;
    private readonly CurrentUserContext _currentUser;

    public VehicleAuditController(
        IVehicleAuditService vehicleAuditService,
        CurrentUserContext currentUser)
    {
        _vehicleAuditService = vehicleAuditService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 分页查询待审核车辆。要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    [HttpGet("pending")]
    public async Task<ActionResult<PendingVehicleAuditPageDto>> GetPending(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _vehicleAuditService.GetPendingPageAsync(
                auditorUserId,
                pageNumber,
                pageSize,
                cancellationToken));
    }

    /// <summary>
    /// 审核通过车辆。
    /// </summary>
    [HttpPost("{vehicleId:long}/approve")]
    public async Task<ActionResult> Approve(
        long vehicleId,
        [FromBody] ReviewVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _vehicleAuditService.ApproveAsync(
                auditorUserId,
                vehicleId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 审核拒绝车辆。必须填写审核意见。
    /// </summary>
    [HttpPost("{vehicleId:long}/reject")]
    public async Task<ActionResult> Reject(
        long vehicleId,
        [FromBody] ReviewVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _vehicleAuditService.RejectAsync(
                auditorUserId,
                vehicleId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询车辆资料人工审核开关状态。要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    [HttpGet("toggle")]
    public async Task<ActionResult<VehicleAuditToggleStateDto>> GetToggle(
        CancellationToken cancellationToken)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _vehicleAuditService.GetToggleStateAsync(
                auditorUserId,
                cancellationToken));
    }

    /// <summary>
    /// 一键自动通过全部存量待审核车辆。
    /// 仅当人工审核开关未启用时允许执行。要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    [HttpPost("auto-approve-pending")]
    public async Task<ActionResult<AutoApprovePendingVehiclesResultDto>> AutoApprovePending(
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _vehicleAuditService.AutoApprovePendingAsync(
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
