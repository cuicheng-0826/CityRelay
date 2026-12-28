using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Vehicles;

/// <summary>
/// 个人车辆档案。
/// 对应数据库表：Vehicles
/// </summary>
public class Vehicle
{
    public long Id { get; set; }

    /// <summary>
    /// 车辆业务编号。
    /// </summary>
    public string VehicleNo { get; set; } = null!;

    /// <summary>
    /// 车辆所有人用户 ID。
    /// </summary>
    public long OwnerUserId { get; set; }

    /// <summary>
    /// 车牌号码。
    /// </summary>
    public string PlateNumber { get; set; } = null!;

    /// <summary>
    /// 规范化车牌号码，用于唯一性检查。
    /// 保存前应统一空格、大小写等格式。
    /// </summary>
    public string PlateNumberNormalized { get; set; } = null!;

    /// <summary>
    /// 车辆类型。
    /// 对应 VehicleType 枚举。
    /// </summary>
    public VehicleType VehicleType { get; set; }

    /// <summary>
    /// 车辆审核状态：
    /// 1 未提交
    /// 2 待审核
    /// 3 审核通过
    /// 4 审核拒绝
    /// </summary>
    public VehicleAuditStatus AuditStatus { get; set; } = VehicleAuditStatus.NotSubmitted;

    /// <summary>
    /// 是否已注销。
    /// 已注销车辆不再占用车牌号码。
    /// </summary>
    public bool IsCancelled { get; set; }

    /// <summary>
    /// 创建时间（UTC）。
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 更新时间（UTC）。
    /// </summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// SQL Server ROWVERSION。
    /// </summary>
    public byte[] RowVersion { get; set; } = null!;

    public User Owner { get; set; } = null!;

    public ICollection<VehicleCertificate> Certificates { get; set; }
        = new List<VehicleCertificate>();

    public ICollection<DriverVehicle> DriverVehicles { get; set; }
        = new List<DriverVehicle>();

    public ICollection<VehicleAuditRecord> AuditRecords { get; set; }
        = new List<VehicleAuditRecord>();
}