namespace CityRelay.Domain.Enums;

/// <summary>
/// 货源审核状态。
/// 与司机、车辆审核状态数值一致，
/// 但属于独立的业务状态流转。
/// </summary>
public enum FreightAuditStatus : byte
{
    NotSubmitted = 1,
    Pending = 2,
    Approved = 3,
    Rejected = 4
}