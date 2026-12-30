using CityRelay.Application.Vehicles;
using CityRelay.Application.Vehicles.Models;
using CityRelay.Domain.Enums;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 车辆基础信息与资料审核接口（DB05）。
/// </summary>
[ApiController]
[Route("api/vehicles")]
public sealed class VehicleController : CityRelayControllerBase
{
    private readonly IVehicleManagementService _vehicleService;
    private readonly IVehicleAuditService _vehicleAuditService;
    private readonly CurrentUserContext _currentUser;

    public VehicleController(
        IVehicleManagementService vehicleService,
        IVehicleAuditService vehicleAuditService,
        CurrentUserContext currentUser)
    {
        _vehicleService = vehicleService;
        _vehicleAuditService = vehicleAuditService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 新增车辆。
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<long>> Create(
        [FromBody] CreateVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        var vehicleId = await ExecuteAsync(() =>
            _vehicleService.CreateAsync(ownerUserId, request, cancellationToken));

        return vehicleId;
    }

    /// <summary>
    /// 修改车辆资料。资料变更后需要重新提交审核。
    /// </summary>
    [HttpPut("{vehicleId:long}")]
    public async Task<ActionResult> Update(
        long vehicleId,
        [FromBody] UpdateVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _vehicleService.UpdateAsync(
                ownerUserId,
                vehicleId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询本人车辆详情。
    /// </summary>
    [HttpGet("{vehicleId:long}")]
    public async Task<ActionResult<VehicleDto>> GetById(
        long vehicleId,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        var result = await _vehicleService.GetByIdAsync(
            ownerUserId,
            vehicleId,
            cancellationToken);

        if (result is null)
        {
            return NotFound(new { message = "车辆不存在或无权操作。" });
        }

        return Ok(result);
    }

    /// <summary>
    /// 分页查询本人车辆。
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<VehiclePageDto>> GetPage(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var ownerUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _vehicleService.GetPageAsync(
                ownerUserId,
                pageNumber,
                pageSize,
                cancellationToken));
    }

    /// <summary>
    /// 变更车辆状态（正常 / 禁用 / 注销）。
    /// </summary>
    [HttpPut("{vehicleId:long}/status")]
    public async Task<ActionResult> ChangeStatus(
        long vehicleId,
        [FromQuery] VehicleStatus targetStatus,
        [FromQuery] byte[] rowVersion,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _vehicleService.ChangeStatusAsync(
                ownerUserId,
                vehicleId,
                targetStatus,
                rowVersion,
                cancellationToken));
    }

    /// <summary>
    /// 提交车辆资料审核。
    /// </summary>
    [HttpPost("{vehicleId:long}/audit")]
    public async Task<ActionResult> SubmitAudit(
        long vehicleId,
        [FromBody] SubmitVehicleAuditRequest request,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _vehicleAuditService.SubmitAsync(
                ownerUserId,
                vehicleId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询本人车辆的审核历史。
    /// </summary>
    [HttpGet("{vehicleId:long}/audit-history")]
    public async Task<ActionResult<VehicleAuditHistoryDto>> GetAuditHistory(
        long vehicleId,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        var result = await _vehicleAuditService.GetHistoryAsync(
            ownerUserId,
            vehicleId,
            cancellationToken);

        if (result is null)
        {
            return NotFound(new { message = "车辆不存在或无权操作。" });
        }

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
