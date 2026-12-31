using CityRelay.Application.Drivers;
using CityRelay.Application.Drivers.Models;
using CityRelay.Domain.Enums;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 司机档案接口（DB04）。
/// </summary>
[ApiController]
[Route("api/drivers")]
public sealed class DriverController : CityRelayControllerBase
{
    private readonly IDriverManagementService _driverService;
    private readonly IDriverQualificationService _qualificationService;
    private readonly CurrentUserContext _currentUser;

    public DriverController(
        IDriverManagementService driverService,
        IDriverQualificationService qualificationService,
        CurrentUserContext currentUser)
    {
        _driverService = driverService;
        _qualificationService = qualificationService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 建立司机档案。同一用户同时只能有一份未注销的司机主资料；
    /// 已注销档案可作为历史保留，注销后可重新建立新档案。
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<long>> Create(
        [FromBody] CreateDriverRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var driverId = await ExecuteAsync(() =>
            _driverService.CreateAsync(userId, request, cancellationToken));

        return driverId;
    }

    /// <summary>
    /// 查询本人司机档案详情。
    /// </summary>
    [HttpGet("current")]
    public async Task<ActionResult<DriverDto>> GetCurrent(
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _driverService.GetByUserIdAsync(
            userId,
            cancellationToken);

        if (result is null)
        {
            return NotFound(new { message = "尚未建立司机档案。" });
        }

        return Ok(result);
    }

    /// <summary>
    /// 查询本人全部司机档案（含已注销历史档案），最新在前。
    /// </summary>
    [HttpGet("mine")]
    public async Task<ActionResult<List<DriverDto>>> GetMine(
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _driverService.GetListByUserIdAsync(
            userId,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// 按主键查询本人司机档案详情。
    /// </summary>
    [HttpGet("{driverId:long}")]
    public async Task<ActionResult<DriverDto>> GetById(
        long driverId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _driverService.GetByIdAsync(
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
    /// 修改司机资料。资料变更后需要重新提交审核。
    /// </summary>
    [HttpPut("{driverId:long}")]
    public async Task<ActionResult> Update(
        long driverId,
        [FromBody] UpdateDriverRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _driverService.UpdateAsync(
                userId,
                driverId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 变更司机业务状态。
    /// 本人自助入口只允许置为注销；禁用与恢复正常属于平台侧动作，
    /// 通过平台侧专用接口（platform-status）执行。
    /// </summary>
    [HttpPut("{driverId:long}/status")]
    public async Task<ActionResult> ChangeStatus(
        long driverId,
        [FromQuery] DriverStatus targetStatus,
        [FromQuery] byte[] rowVersion,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _driverService.ChangeStatusAsync(
                userId,
                driverId,
                targetStatus,
                rowVersion,
                cancellationToken));
    }

    /// <summary>
    /// 平台侧变更司机业务状态（仅支持禁用与恢复正常）。
    /// 要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    [HttpPut("{driverId:long}/platform-status")]
    public async Task<ActionResult> ChangeStatusByPlatform(
        long driverId,
        [FromQuery] DriverStatus targetStatus,
        [FromQuery] byte[] rowVersion,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _driverService.ChangeStatusByPlatformAsync(
                operatorUserId,
                driverId,
                targetStatus,
                rowVersion,
                cancellationToken));
    }

    /// <summary>
    /// 查询本人司机报价资格判定结论。
    /// </summary>
    [HttpGet("qualification")]
    public async Task<ActionResult<DriverQualificationDto>> GetQualification(
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _qualificationService.EvaluateAsync(
            userId,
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
