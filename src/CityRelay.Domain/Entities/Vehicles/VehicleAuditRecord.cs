using CityRelay.Domain.Entities.Users;

namespace CityRelay.Domain.Entities.Vehicles;

/// <summary>
/// 车辆及车辆证件审核历史。
/// 对应数据库表：VehicleAuditRecords
/// </summary>
public class VehicleAuditRecord
{
    public long Id { get; set; }

    public long VehicleId { get; set; }

    /// <summary>
    /// 审核对象类型：
    /// 1 车辆档案
    /// 2 车辆证件
    /// </summary>
    public byte AuditTargetType { get; set; }

    /// <summary>
    /// 审核车辆证件时填写。
    /// 审核车辆档案时为空。
    /// </summary>
    public long? VehicleCertificateId { get; set; }

    public byte? PreviousAuditStatus { get; set; }

    public byte AuditStatus { get; set; }

    public string? AuditRemark { get; set; }

    public long AuditorUserId { get; set; }

    public DateTime AuditedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public Vehicle Vehicle { get; set; } = null!;

    public VehicleCertificate? VehicleCertificate { get; set; }

    public User Auditor { get; set; } = null!;
}