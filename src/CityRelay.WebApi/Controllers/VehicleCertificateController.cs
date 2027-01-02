using CityRelay.Application.Vehicles;
using CityRelay.Application.Vehicles.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 车辆证件接口（DB05）。
/// 证件管理由所属车辆所有人操作；审核端点（pending/approve/reject）供平台后台审核人员使用，
/// 要求持有 VEHICLE_AUDIT 权限。
/// </summary>
[ApiController]
[Route("api/vehicle-certificates")]
public sealed class VehicleCertificateController : CityRelayControllerBase
{
    private readonly IVehicleCertificateService _certificateService;
    private readonly CurrentUserContext _currentUser;

    public VehicleCertificateController(
        IVehicleCertificateService certificateService,
        CurrentUserContext currentUser)
    {
        _certificateService = certificateService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 新增车辆证件当前版本。
    /// </summary>
    [HttpPost("vehicles/{vehicleId:long}")]
    public async Task<ActionResult<long>> Create(
        long vehicleId,
        [FromBody] CreateVehicleCertificateRequest request,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        var certificateId = await ExecuteAsync(() =>
            _certificateService.CreateAsync(
                ownerUserId,
                vehicleId,
                request,
                cancellationToken));

        return certificateId;
    }

    /// <summary>
    /// 修改未提交或审核拒绝的当前版本证件。
    /// </summary>
    [HttpPut("{certificateId:long}")]
    public async Task<ActionResult> Update(
        long certificateId,
        [FromBody] UpdateVehicleCertificateRequest request,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _certificateService.UpdateAsync(
                ownerUserId,
                certificateId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 证件换发：保留旧版本并新增当前版本。
    /// </summary>
    [HttpPost("{certificateId:long}/versions")]
    public async Task<ActionResult<long>> CreateNewVersion(
        long certificateId,
        [FromBody] CreateVehicleCertificateRequest request,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        var newCertificateId = await ExecuteAsync(() =>
            _certificateService.CreateNewVersionAsync(
                ownerUserId,
                certificateId,
                request,
                cancellationToken));

        return newCertificateId;
    }

    /// <summary>
    /// 提交证件审核。仅当前版本、未提交或审核拒绝状态允许提交。
    /// </summary>
    [HttpPost("{certificateId:long}/audit")]
    public async Task<ActionResult> SubmitAudit(
        long certificateId,
        [FromQuery] byte[] rowVersion,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _certificateService.SubmitAuditAsync(
                ownerUserId,
                certificateId,
                rowVersion,
                cancellationToken));
    }

    /// <summary>
    /// 分页查询待审核车辆证件。要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    [HttpGet("pending")]
    public async Task<ActionResult<PendingVehicleCertificateAuditPageDto>> GetPending(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _certificateService.GetPendingPageAsync(
                auditorUserId,
                pageNumber,
                pageSize,
                cancellationToken));
    }

    /// <summary>
    /// 审核通过车辆证件。
    /// </summary>
    [HttpPost("{certificateId:long}/approve")]
    public async Task<ActionResult> Approve(
        long certificateId,
        [FromBody] ReviewVehicleCertificateRequest request,
        CancellationToken cancellationToken)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _certificateService.ApproveAsync(
                auditorUserId,
                certificateId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 审核拒绝车辆证件。必须填写审核意见。
    /// </summary>
    [HttpPost("{certificateId:long}/reject")]
    public async Task<ActionResult> Reject(
        long certificateId,
        [FromBody] ReviewVehicleCertificateRequest request,
        CancellationToken cancellationToken)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _certificateService.RejectAsync(
                auditorUserId,
                certificateId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询证件详情。
    /// </summary>
    [HttpGet("{certificateId:long}")]
    public async Task<ActionResult<VehicleCertificateDto>> GetById(
        long certificateId,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        var result = await _certificateService.GetByIdAsync(
            ownerUserId,
            certificateId,
            cancellationToken);

        if (result is null)
        {
            return NotFound(new { message = "车辆证件不存在或无权操作。" });
        }

        return Ok(result);
    }

    /// <summary>
    /// 查询车辆全部证件版本，包含历史版本。
    /// </summary>
    [HttpGet("vehicles/{vehicleId:long}")]
    public async Task<ActionResult<VehicleCertificateListDto>> GetByVehicle(
        long vehicleId,
        CancellationToken cancellationToken)
    {
        var ownerUserId = RequireUserId();

        var result = await _certificateService.GetByVehicleAsync(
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
    /// 查询车辆证件人工审核开关状态。
    /// 任何账户正常的已认证调用者均可读取开关状态；
    /// 当前待审核数量仅对持有 VEHICLE_AUDIT 权限的调用者返回。
    /// </summary>
    [HttpGet("toggle")]
    public async Task<ActionResult<VehicleCertificateToggleStateDto>> GetToggle(
        CancellationToken cancellationToken)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _certificateService.GetToggleStateAsync(
                auditorUserId,
                cancellationToken));
    }

    /// <summary>
    /// 一键自动通过全部存量待审核车辆证件（仅当前版本）。
    /// 仅当人工审核开关未启用时允许执行。要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    [HttpPost("auto-approve-pending")]
    public async Task<ActionResult<AutoApprovePendingVehicleCertificatesResultDto>> AutoApprovePending(
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _certificateService.AutoApprovePendingAsync(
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
