using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Enums;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 货源浏览接口（DB06，司机侧）。
/// </summary>
[ApiController]
[Route("api/freight-browse")]
public sealed class FreightBrowseController : CityRelayControllerBase
{
    private readonly IFreightBrowseService _browseService;
    private readonly CurrentUserContext _currentUser;

    public FreightBrowseController(
        IFreightBrowseService browseService,
        CurrentUserContext currentUser)
    {
        _browseService = browseService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 分页浏览可报价货源。
    /// 只返回招募中、审核通过且未过期的货源。
    /// 支持按装货时间类型与车型要求筛选（小程序货源大厅快捷筛选 chips）。
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<FreightPageDto>> Browse(
        [FromQuery] string? originProvinceCode,
        [FromQuery] string? originCityCode,
        [FromQuery] string? destinationProvinceCode,
        [FromQuery] string? destinationCityCode,
        [FromQuery] FreightLoadingTimeType? loadingTimeType,
        [FromQuery] VehicleType? requiredVehicleType,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        var result = await ExecuteAsync(() =>
            _browseService.BrowseAsync(
                userId,
                new BrowseFreightQuery
                {
                    OriginProvinceCode = originProvinceCode,
                    OriginCityCode = originCityCode,
                    DestinationProvinceCode = destinationProvinceCode,
                    DestinationCityCode = destinationCityCode,
                    LoadingTimeType = loadingTimeType,
                    RequiredVehicleType = requiredVehicleType,
                    PageIndex = pageIndex,
                    PageSize = pageSize
                },
                cancellationToken));

        return result;
    }

    /// <summary>
    /// 查询货源详情并按权限返回敏感字段。
    /// 发布人可见全部敏感信息；司机仅可见起点地址与装货联系电话。
    /// </summary>
    [HttpGet("{freightId:long}")]
    public async Task<ActionResult<FreightDto>> GetDetail(
        long freightId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _browseService.GetDetailAsync(
            userId,
            freightId,
            cancellationToken);

        if (result is null)
        {
            return NotFound(new { message = "货源不存在或不可见。" });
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
