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
    /// </summary>
    public string PlateNumberNormalized { get; set; } = null!;

    /// <summary>
    /// 车辆类型。
    /// </summary>
    public VehicleType VehicleType { get; set; }

    /// <summary>
    /// 车长（米）。
    /// </summary>
    public decimal? VehicleLength { get; set; }

    /// <summary>
    /// 载重（吨）。
    /// </summary>
    public decimal? LoadWeight { get; set; }

    /// <summary>
    /// 车辆状态：1 正常、2 禁用、3 注销。
    /// </summary>
    public VehicleStatus VehicleStatus { get; set; } = VehicleStatus.Normal;

    /// <summary>
    /// 车辆审核状态：1 未提交、2 待审核、3 审核通过、4 审核拒绝。
    /// </summary>
    public VehicleAuditStatus AuditStatus { get; set; } = VehicleAuditStatus.NotSubmitted;

    /// <summary>
    /// 最近审核意见。
    /// </summary>
    public string? LastAuditRemark { get; set; }

    /// <summary>
    /// 最近审核人用户 ID。
    /// </summary>
    public long? LastAuditedByUserId { get; set; }

    /// <summary>
    /// 最近审核时间（UTC）。
    /// </summary>
    public DateTime? LastAuditedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public User Owner { get; set; } = null!;

    public User? LastAuditedByUser { get; set; }

    public ICollection<VehicleCertificate> Certificates { get; set; }
        = new List<VehicleCertificate>();

    public ICollection<DriverVehicle> DriverVehicles { get; set; }
        = new List<DriverVehicle>();

    public ICollection<VehicleAuditRecord> AuditRecords { get; set; }
        = new List<VehicleAuditRecord>();
}
