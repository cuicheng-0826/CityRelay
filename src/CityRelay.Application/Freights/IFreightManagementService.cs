using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Enums;

namespace CityRelay.Application.Freights;

/// <summary>
/// 货源档案管理服务。
/// </summary>
public interface IFreightManagementService
{
    /// <summary>
    /// 发布货源，返回货源主键。
    /// </summary>
    Task<long> CreateAsync(
        long publisherUserId,
        CreateFreightRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询本人货源详情，敏感字段解密返回。
    /// </summary>
    Task<FreightDto?> GetOwnFreightAsync(
        long publisherUserId,
        long freightId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 修改本人货源。
    /// </summary>
    Task UpdateAsync(
        long publisherUserId,
        long freightId,
        UpdateFreightRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 变更本人货源业务状态。
    /// </summary>
    Task ChangeStatusAsync(
        long publisherUserId,
        long freightId,
        ChangeFreightStatusRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询本人货源分页列表。
    /// </summary>
    Task<FreightPageDto> GetOwnFreightsAsync(
        long publisherUserId,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default);
}
