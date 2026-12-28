using CityRelay.Domain.Entities.Users;

namespace CityRelay.Domain.Entities.Drivers;

/// <summary>
/// 司机审核历史记录。
/// 对应数据库表：DriverAuditRecords
/// </summary>
public class DriverAuditRecord
{
    public long Id { get; set; }

    /// <summary>
    /// 所属司机 ID。
    /// </summary>
    public long DriverId { get; set; }

    /// <summary>
    /// 审核对象类型：
    /// 1 司机档案
    /// 2 司机证件
    /// </summary>
    public byte AuditTargetType { get; set; }

    /// <summary>
    /// 对应证件 ID。
    /// 审核司机档案时为空。
    /// </summary>
    public long? DriverCertificateId { get; set; }

    /// <summary>
    /// 审核前状态。
    /// </summary>
    public byte? PreviousAuditStatus { get; set; }

    /// <summary>
    /// 审核后状态。
    /// </summary>
    public byte AuditStatus { get; set; }

    /// <summary>
    /// 审核意见。
    /// </summary>
    public string? AuditRemark { get; set; }

    /// <summary>
    /// 审核人员用户 ID。
    /// </summary>
    public long AuditorUserId { get; set; }

    /// <summary>
    /// 审核时间（UTC）。
    /// </summary>
    public DateTime AuditedAt { get; set; }

    /// <summary>
    /// 记录创建时间（UTC）。
    /// </summary>
    public DateTime CreatedAt { get; set; }

    public Driver Driver { get; set; } = null!;

    public DriverCertificate? DriverCertificate { get; set; }

    public User Auditor { get; set; } = null!;
}