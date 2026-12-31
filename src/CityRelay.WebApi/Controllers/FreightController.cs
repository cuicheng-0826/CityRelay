using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 货源档案接口（DB06）。
/// </summary>
[ApiController]
[Route("api/freights")]
public sealed class FreightController : CityRelayControllerBase
{
    private readonly IFreightManagementService _freightService;
    private readonly CurrentUserContext _currentUser;

    public FreightController(
        IFreightManagementService freightService,
        CurrentUserContext currentUser)
    {
        _freightService = freightService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 发布货源。新建货源为草稿状态，由发布人自行上架后进入招募。
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<long>> Create(
        [FromBody] CreateFreightRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var freightId = await ExecuteAsync(() =>
            _freightService.CreateAsync(userId, request, cancellationToken));

        return freightId;
    }

    /// <summary>
    /// 查询本人货源详情，敏感字段解密返回。
    /// </summary>
    [HttpGet("{freightId:long}")]
    public async Task<ActionResult<FreightDto>> GetById(
        long freightId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _freightService.GetOwnFreightAsync(
            userId,
            freightId,
            cancellationToken);

        if (result is null)
        {
            return NotFound(new { message = "货源不存在或无权操作。" });
        }

        return Ok(result);
    }

    /// <summary>
    /// 修改本人货源。影响报价条件的字段变更会递增货源版本并失效旧报价。
    /// </summary>
    [HttpPut("{freightId:long}")]
    public async Task<ActionResult> Update(
        long freightId,
        [FromBody] UpdateFreightRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _freightService.UpdateAsync(
                userId,
                freightId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 变更本人货源业务状态（上架、暂停、恢复、下架、置过期）。
    /// 上架仅限货源发布人本人操作，无需管理员审核。
    /// </summary>
    [HttpPut("{freightId:long}/status")]
    public async Task<ActionResult> ChangeStatus(
        long freightId,
        [FromBody] ChangeFreightStatusRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _freightService.ChangeStatusAsync(
                userId,
                freightId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询本人货源分页列表，不含敏感明文。
    /// </summary>
    [HttpGet("mine")]
    public async Task<ActionResult<FreightPageDto>> GetMine(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _freightService.GetOwnFreightsAsync(
                userId,
                pageIndex,
                pageSize,
                cancellationToken));

        return result;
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
