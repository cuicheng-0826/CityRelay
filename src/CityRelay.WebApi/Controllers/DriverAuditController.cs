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
