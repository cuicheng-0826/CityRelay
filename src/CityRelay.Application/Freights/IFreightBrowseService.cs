using CityRelay.Application.Freights.Models;

namespace CityRelay.Application.Freights;

/// <summary>
/// 货源浏览服务（司机侧）。
/// </summary>
public interface IFreightBrowseService
{
    /// <summary>
    /// 分页浏览可报价货源。
    /// 只返回招募中、审核通过且未过期的货源，
    /// 并按可见性过滤，指定司机优先货源优先展示。
    /// </summary>
    Task<FreightPageDto> BrowseAsync(
        long driverUserId,
        BrowseFreightQuery query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询货源详情并按权限返回敏感字段。
    /// 发布人可见全部敏感信息；司机仅可见起点地址与装货联系电话。
    /// </summary>
    Task<FreightDto?> GetDetailAsync(
        long requesterUserId,
        long freightId,
        CancellationToken cancellationToken = default);
}
