using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Vehicles;

/// <summary>
/// 车辆审核历史。
/// 对应数据库表：VehicleAuditRecords
/// </summary>
public class VehicleAuditRecord
{
    public long Id { get; set; }

    /// <summary>
    /// 审核记录编号。
    /// </summary>
    public string AuditRecordNo { get; set; } = null!;

    public long VehicleId { get; set; }

    /// <summary>
    /// 审核动作：1 提交、2 通过、3 拒绝、4 重新提交。
    /// </summary>
    public AuditActionType AuditAction { get; set; }

    public byte? PreviousAuditStatus { get; set; }

    public byte CurrentAuditStatus { get; set; }

    public string? AuditRemark { get; set; }

    public long? OperatorUserId { get; set; }

    /// <summary>
    /// 操作人类型：1 普通用户、2 平台后台管理员、3 系统。
    /// </summary>
    public AuditOperatorType OperatorType { get; set; }

    public DateTime CreatedAt { get; set; }

    public Vehicle Vehicle { get; set; } = null!;

    public User? OperatorUser { get; set; }
}
