using CityRelay.Application.Freights.Models;

namespace CityRelay.Application.Freights;

/// <summary>
/// 货源指定司机名单服务。
/// </summary>
public interface IFreightTargetService
{
    /// <summary>
    /// 添加指定司机。
    /// </summary>
    Task<long> AddAsync(
        long publisherUserId,
        long freightId,
        AddFreightTargetRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 移除指定司机。
    /// </summary>
    Task RemoveAsync(
        long publisherUserId,
        long freightId,
        RemoveFreightTargetRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询指定司机名单。
    /// </summary>
    Task<IReadOnlyList<FreightTargetDto>> GetListAsync(
        long publisherUserId,
        long freightId,
        CancellationToken cancellationToken = default);
}
