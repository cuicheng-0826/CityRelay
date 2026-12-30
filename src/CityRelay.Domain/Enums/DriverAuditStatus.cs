namespace CityRelay.Domain.Enums;

/// <summary>
/// 司机资料审核状态。
/// 对应 Drivers.AuditStatus（R3.1 CHECK：IN (1,2,3,4)）。
/// </summary>
public enum DriverAuditStatus : byte
{
    /// <summary>
    /// 未提交。
    /// </summary>
    NotSubmitted = 1,

    /// <summary>
    /// 待审核。
    /// </summary>
    Pending = 2,

    /// <summary>
    /// 审核通过。
    /// </summary>
    Approved = 3,

    /// <summary>
    /// 审核拒绝。
    /// </summary>
    Rejected = 4
}