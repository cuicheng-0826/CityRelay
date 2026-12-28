namespace CityRelay.Domain.Constants;

/// <summary>
/// 领域层已确认的校验边界。
///
/// 只保存 R3.1 已经明确的业务规则，
/// 不在这里臆造未确认的限制。
/// </summary>
public static class DomainValidationLimits
{
    /// <summary>
    /// 最小议价轮次。
    /// </summary>
    public const int MinimumNegotiationRound = 0;

    /// <summary>
    /// 车辆类型最小编码。
    /// </summary>
    public const int MinimumVehicleTypeCode = 1;

    /// <summary>
    /// 车辆类型最大编码。
    /// </summary>
    public const int MaximumVehicleTypeCode = 8;
}