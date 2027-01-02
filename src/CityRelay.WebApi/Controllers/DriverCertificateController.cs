using CityRelay.Application.Drivers;
using CityRelay.Application.Drivers.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 司机证件接口（DB04）。
/// </summary>
[ApiController]
[Route("api/driver-certificates")]
public sealed class DriverCertificateController : CityRelayControllerBase
{
    private readonly IDriverCertificateService _certificateService;
    private readonly CurrentUserContext _currentUser;

    public DriverCertificateController(
        IDriverCertificateService certificateService,
        CurrentUserContext currentUser)
    {
        _certificateService = certificateService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 新增司机证件当前版本。
    /// </summary>
    [HttpPost("drivers/{driverId:long}")]
    public async Task<ActionResult<long>> Create(
        long driverId,
        [FromBody] CreateDriverCertificateRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var certificateId = await ExecuteAsync(() =>
            _certificateService.CreateAsync(
                userId,
                driverId,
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
        [FromBody] UpdateDriverCertificateRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _certificateService.UpdateAsync(
                userId,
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
        [FromBody] CreateDriverCertificateRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var newCertificateId = await ExecuteAsync(() =>
            _certificateService.CreateNewVersionAsync(
                userId,
                certificateId,
                request,
                cancellationToken));

        return newCertificateId;
    }

    /// <summary>
    /// 提交证件审核。
    /// </summary>
    [HttpPost("{certificateId:long}/audit")]
    public async Task<ActionResult> SubmitAudit(
        long certificateId,
        [FromQuery] byte[] rowVersion,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _certificateService.SubmitAuditAsync(
                userId,
                certificateId,
                rowVersion,
                cancellationToken));
    }

    /// <summary>
    /// 审核通过证件。
    /// </summary>
    [HttpPost("{certificateId:long}/approve")]
    public async Task<ActionResult> Approve(
        long certificateId,
        [FromBody] ReviewDriverCertificateRequest request,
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
    /// 审核拒绝证件。必须填写审核意见。
    /// </summary>
    [HttpPost("{certificateId:long}/reject")]
    public async Task<ActionResult> Reject(
        long certificateId,
        [FromBody] ReviewDriverCertificateRequest request,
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
    public async Task<ActionResult<DriverCertificateDto>> GetById(
        long certificateId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _certificateService.GetByIdAsync(
            userId,
            certificateId,
            cancellationToken);

        if (result is null)
        {
            return NotFound(new { message = "司机证件不存在或无权操作。" });
        }

        return Ok(result);
    }

    /// <summary>
    /// 查询司机全部证件版本，包含历史版本。
    /// </summary>
    [HttpGet("drivers/{driverId:long}")]
    public async Task<ActionResult<DriverCertificateListDto>> GetByDriver(
        long driverId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _certificateService.GetByDriverAsync(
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
    /// 查询司机证件人工审核开关状态。
    /// 任何账户正常的已认证调用者均可读取开关状态；
    /// 当前待审核数量仅对持有 DRIVER_AUDIT 权限的调用者返回。
    /// </summary>
    [HttpGet("toggle")]
    public async Task<ActionResult<DriverCertificateToggleStateDto>> GetToggle(
        CancellationToken cancellationToken)
    {
        var auditorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _certificateService.GetToggleStateAsync(
                auditorUserId,
                cancellationToken));
    }

    /// <summary>
    /// 一键自动通过全部存量待审核司机证件（仅当前版本）。
    /// 仅当人工审核开关未启用时允许执行。要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    [HttpPost("auto-approve-pending")]
    public async Task<ActionResult<AutoApprovePendingCertificatesResultDto>> AutoApprovePending(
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
