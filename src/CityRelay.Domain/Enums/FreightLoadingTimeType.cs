namespace CityRelay.Domain.Enums;

/// <summary>
/// 货源装货时间类型。
/// </summary>
public enum FreightLoadingTimeType : byte
{
    /// <summary>
    /// 指定时间段。
    /// </summary>
    SpecifiedRange = 1,

    /// <summary>
    /// 时间可协商。
    /// </summary>
    Negotiable = 2,

    /// <summary>
    /// 尽快装货。
    /// </summary>
    AsSoonAsPossible = 3
}