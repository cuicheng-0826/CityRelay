namespace CityRelay.Domain.Enums;

/// <summary>
/// 车辆状态。
/// </summary>
public enum VehicleStatus : byte
{
    /// <summary>
    /// 正常。
    /// </summary>
    Normal = 1,

    /// <summary>
    /// 禁用。
    /// </summary>
    Disabled = 2,

    /// <summary>
    /// 已注销。
    /// </summary>
    Cancelled = 3
}