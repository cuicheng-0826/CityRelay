namespace CityRelay.Domain.Enums;

/// <summary>
/// 司机与车辆授权状态。
/// </summary>
public enum DriverVehicleAuthorizationStatus : byte
{
    /// <summary>
    /// 授权有效。
    /// </summary>
    Active = 1,

    /// <summary>
    /// 授权已撤销。
    /// </summary>
    Revoked = 2,

    /// <summary>
    /// 授权已过期。
    /// </summary>
    Expired = 3
}