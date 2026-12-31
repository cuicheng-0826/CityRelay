namespace CityRelay.Domain.Enums;

/// <summary>
/// 货源价格模式。
/// </summary>
public enum FreightPricingType : byte
{
    /// <summary>
    /// 固定价格。
    /// </summary>
    Fixed = 1,

    /// <summary>
    /// 司机自由报价。
    /// </summary>
    DriverQuotation = 2,

    /// <summary>
    /// 固定价格，允许议价。
    /// </summary>
    FixedNegotiable = 3
}