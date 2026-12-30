namespace CityRelay.Domain.Enums;

/// <summary>
/// 审核动作类型。
/// 对应 DriverAuditRecords.AuditAction、VehicleAuditRecords.AuditAction、
/// FreightAuditRecords.AuditAction（R3.1 CHECK：IN (1,2,3,4)）。
/// </summary>
public enum AuditActionType : byte
{
    /// <summary>
    /// 提交审核。
    /// </summary>
    Submitted = 1,

    /// <summary>
    /// 审核通过。
    /// </summary>
    Approved = 2,

    /// <summary>
    /// 审核拒绝。
    /// </summary>
    Rejected = 3,

    /// <summary>
    /// 重新提交（被拒绝后再次提交）。
    /// </summary>
    Resubmitted = 4
}
