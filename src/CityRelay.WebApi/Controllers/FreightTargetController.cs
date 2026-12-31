using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 货源指定司机名单接口（DB06）。
/// </summary>
[ApiController]
[Route("api/freight-targets")]
public sealed class FreightTargetController : CityRelayControllerBase
{
    private readonly IFreightTargetService _targetService;
    private readonly CurrentUserContext _currentUser;

    public FreightTargetController(
        IFreightTargetService targetService,
        CurrentUserContext currentUser)
    {
        _targetService = targetService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 添加指定司机。公开可见的货源不允许维护名单。
    /// </summary>
    [HttpPost("{freightId:long}")]
    public async Task<ActionResult<long>> Add(
        long freightId,
        [FromBody] AddFreightTargetRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var targetId = await ExecuteAsync(() =>
            _targetService.AddAsync(
                userId,
                freightId,
                request,
                cancellationToken));

        return targetId;
    }

    /// <summary>
    /// 移除指定司机。
    /// </summary>
    [HttpDelete("{freightId:long}")]
    public async Task<ActionResult> Remove(
        long freightId,
        [FromBody] RemoveFreightTargetRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _targetService.RemoveAsync(
                userId,
                freightId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询本人货源的指定司机名单。
    /// </summary>
    [HttpGet("{freightId:long}")]
    public async Task<ActionResult<IReadOnlyList<FreightTargetDto>>> GetList(
        long freightId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _targetService.GetListAsync(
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
