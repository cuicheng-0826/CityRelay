namespace CityRelay.Domain.Enums;

/// <summary>
/// 车辆类型。
/// DB05 和 DB06 必须共用同一套车辆类型定义。
/// </summary>
public enum VehicleType
{
    /// <summary>
    /// 平板车。
    /// </summary>
    Flatbed = 1,

    /// <summary>
    /// 高栏车。
    /// </summary>
    HighSided = 2,

    /// <summary>
    /// 厢式车。
    /// </summary>
    Van = 3,

    /// <summary>
    /// 仓栅车。
    /// </summary>
    Fence = 4,

    /// <summary>
    /// 自卸车。
    /// </summary>
    DumpTruck = 5,

    /// <summary>
    /// 冷藏车。
    /// </summary>
    Refrigerated = 6,

    /// <summary>
    /// 牵引车。
    /// </summary>
    Tractor = 7,

    /// <summary>
    /// 其他。
    /// </summary>
    Other = 8
}