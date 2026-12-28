namespace CityRelay.Domain.Enums;

/// <summary>
/// 车辆资料审核状态。
/// </summary>
public enum VehicleAuditStatus
{
    NotSubmitted = 1,
    Pending = 2,
    Approved = 3,
    Rejected = 4
}