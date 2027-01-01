using CityRelay.Application.Admin;
using CityRelay.Application.Admin.Models;
using CityRelay.Domain.Enums;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 平台后台数据接口：全部用户、全部司机（含详情与关联证件）、全部货源（含状态变更）、全部订单（撮合成交记录）。
/// 各接口按模块权限码判定访问资格：用户列表与状态变更 RBAC_MANAGE、司机列表与详情 DRIVER_AUDIT、
/// 货源列表查询 FREIGHT_AUDIT、货源状态变更需 PLATFORM_ADMIN 角色 + FREIGHT_AUDIT 权限、订单列表 DEAL_MANAGE。
/// 司机状态变更复用 PUT api/drivers/{driverId}/platform-status。
/// </summary>
[ApiController]
[Route("api/admin")]
public sealed class AdminController : CityRelayControllerBase
{
    private readonly IAdminQueryService _adminQueryService;
    private readonly IAdminUserService _adminUserService;
    private readonly IAdminFreightService _adminFreightService;
    private readonly CurrentUserContext _currentUser;

    public AdminController(
        IAdminQueryService adminQueryService,
        IAdminUserService adminUserService,
        IAdminFreightService adminFreightService,
        CurrentUserContext currentUser)
    {
        _adminQueryService = adminQueryService;
        _adminUserService = adminUserService;
        _adminFreightService = adminFreightService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 分页查询全部用户（关键字、账户状态筛选与基础排序）。
    /// 要求操作人持有 RBAC_MANAGE 权限。
    /// </summary>
    [HttpGet("users")]
    public Task<ActionResult<AdminUserPageDto>> GetUsers(
        [FromQuery] AdminUserQueryRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _adminQueryService.GetUsersPageAsync(
                operatorUserId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 分页查询全部司机档案（含已注销历史档案；支持状态筛选与基础排序）。
    /// 要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    [HttpGet("drivers")]
    public Task<ActionResult<AdminDriverPageDto>> GetDrivers(
        [FromQuery] AdminDriverQueryRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _adminQueryService.GetDriversPageAsync(
                operatorUserId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询单个司机档案详情及其关联证件列表（无证件时返回空列表）。
    /// 要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    [HttpGet("drivers/{driverId:long}")]
    public Task<ActionResult<AdminDriverDetailDto>> GetDriverDetail(
        long driverId,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _adminQueryService.GetDriverDetailAsync(
                operatorUserId,
                driverId,
                cancellationToken));
    }

    /// <summary>
    /// 分页查询全部货源（支持关键字、货源状态与审核状态筛选及基础排序）。
    /// 要求操作人持有 FREIGHT_AUDIT 权限；返回项含并发令牌 rowVersion。
    /// </summary>
    [HttpGet("freights")]
    public Task<ActionResult<AdminFreightPageDto>> GetFreights(
        [FromQuery] AdminFreightQueryRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _adminQueryService.GetFreightsPageAsync(
                operatorUserId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 后台变更货源业务状态（仅支持上架/恢复上架与下架）。
    /// 要求操作人同时具备 PLATFORM_ADMIN 角色与 FREIGHT_AUDIT 权限；
    /// 请求须携带并发令牌 rowVersion。
    /// </summary>
    [HttpPut("freights/{freightId:long}/status")]
    public Task<ActionResult> ChangeFreightStatus(
        long freightId,
        [FromQuery] FreightStatus targetStatus,
        [FromQuery] byte[] rowVersion,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _adminFreightService.ChangeStatusAsync(
                operatorUserId,
                freightId,
                targetStatus,
                rowVersion,
                cancellationToken));
    }

    /// <summary>
    /// 分页查询全部订单（撮合成交记录；支持成交状态筛选与基础排序）。
    /// 要求操作人持有 DEAL_MANAGE 权限。
    /// </summary>
    [HttpGet("deals")]
    public Task<ActionResult<AdminDealPageDto>> GetDeals(
        [FromQuery] AdminDealQueryRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _adminQueryService.GetDealsPageAsync(
                operatorUserId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 分页查询司机证件审核列表（含历史版本；支持司机姓名、手机号、证件状态与更新时间范围筛选）。
    /// 要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    [HttpGet("driver-certificates")]
    public Task<ActionResult<AdminDriverCertificatePageDto>> GetDriverCertificates(
        [FromQuery] AdminDriverCertificateQueryRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _adminQueryService.GetDriverCertificatesPageAsync(
                operatorUserId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 后台变更用户账户状态（禁用、恢复正常与代用户注销）。
    /// 要求操作人持有 RBAC_MANAGE 权限；请求须携带并发令牌 rowVersion。
    /// </summary>
    [HttpPut("users/{userId:long}/status")]
    public async Task<ActionResult> ChangeUserStatus(
        long userId,
        [FromQuery] UserStatus targetStatus,
        [FromQuery] byte[] rowVersion,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return await ExecuteAsync(() =>
            _adminUserService.ChangeUserStatusAsync(
                operatorUserId,
                userId,
                targetStatus,
                rowVersion,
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
