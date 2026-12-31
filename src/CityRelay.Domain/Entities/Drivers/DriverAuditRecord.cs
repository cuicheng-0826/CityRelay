using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Drivers;

/// <summary>
/// 司机审核历史记录。
/// 对应数据库表：DriverAuditRecords
/// </summary>
public class DriverAuditRecord
{
    public long Id { get; set; }

    /// <summary>
    /// 审核记录编号。
    /// </summary>
    public string AuditRecordNo { get; set; } = null!;

    /// <summary>
    /// 所属司机 ID。
    /// </summary>
    public long DriverId { get; set; }

    /// <summary>
    /// 审核动作：1 提交、2 通过、3 拒绝、4 重新提交。
    /// </summary>
    public AuditActionType AuditAction { get; set; }

    /// <summary>
    /// 审核前状态。
    /// </summary>
    public DriverAuditStatus? PreviousAuditStatus { get; set; }

    /// <summary>
    /// 审核后状态。
    /// </summary>
    public DriverAuditStatus CurrentAuditStatus { get; set; }

    /// <summary>
    /// 审核意见。
    /// </summary>
    public string? AuditRemark { get; set; }

    /// <summary>
    /// 操作人用户 ID。
    /// </summary>
    public long? OperatorUserId { get; set; }

    /// <summary>
    /// 操作人类型：1 普通用户、2 平台后台管理员、3 系统。
    /// </summary>
    public AuditOperatorType OperatorType { get; set; }

    /// <summary>
    /// 记录创建时间（UTC）。
    /// </summary>
    public DateTime CreatedAt { get; set; }

    public Driver Driver { get; set; } = null!;

    public User? OperatorUser { get; set; }
}
