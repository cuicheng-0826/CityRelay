
using CityRelay.Domain.Enums;

namespace CityRelay.Application.Vehicles;

/// <summary>
/// 司机车辆授权服务。
/// </summary>
public interface IDriverVehicleAuthorizationService
{
    /// <summary>
    /// 创建司机车辆授权。
    /// </summary>
    Task<long> GrantAsync(
        long driverId,
        long vehicleId,
        DriverVehicleAuthorizationType authorizationType,
        long authorizedByUserId,
        DateTime startAt,
        DateTime? endAt,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 撤销司机车辆授权。
    /// </summary>
    Task RevokeAsync(
        long driverVehicleId,
        long operatorUserId,
        CancellationToken cancellationToken = default);
}
