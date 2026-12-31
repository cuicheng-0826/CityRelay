namespace CityRelay.Domain.Enums;

/// <summary>
/// 货源可见范围。
/// </summary>
public enum FreightVisibilityType : byte
{
    /// <summary>
    /// 公开。
    /// </summary>
    Public = 1,

    /// <summary>
    /// 仅指定司机可见。
    /// </summary>
    AssignedDriversOnly = 2,

    /// <summary>
    /// 公开，同时指定司机优先。
    /// </summary>
    PublicWithAssignedDriversPriority = 3
}