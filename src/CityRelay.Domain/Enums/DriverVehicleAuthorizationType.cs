namespace CityRelay.Domain.Enums;

/// <summary>
/// 司机与车辆授权类型。
/// 对应 DriverVehicles.AuthorizationType（R3.1 CHECK：IN (1,2)）。
/// </summary>
public enum DriverVehicleAuthorizationType : byte
{
    /// <summary>
    /// 本人车辆使用。司机本人即车辆所有人。
    /// </summary>
    SelfOwned = 1,

    /// <summary>
    /// 车主授权使用。司机与车辆所有人不是同一人，必须存在有效授权。
    /// </summary>
    OwnerAuthorized = 2
}
