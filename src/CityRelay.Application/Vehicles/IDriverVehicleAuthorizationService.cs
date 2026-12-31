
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

    /// <summary>
    /// 判断指定司机与车辆之间是否存在有效授权。
    /// 有效授权要求授权状态为有效，且当前时间落在半开区间 [StartAt, EndAt) 内。
    /// </summary>
    /// <param name="driverId">司机标识。</param>
    /// <param name="vehicleId">车辆标识。</param>
    /// <param name="at">判定时刻，默认为当前 UTC 时间。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<bool> HasActiveAuthorizationAsync(
        long driverId,
        long vehicleId,
        DateTime? at = null,
        CancellationToken cancellationToken = default);
}
