using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Drivers;

/// <summary>
/// 个人司机档案。
/// 对应数据库表：Drivers
/// </summary>
public class Driver
{
    public long Id { get; set; }

    /// <summary>
    /// 司机业务编号。
    /// </summary>
    public string DriverNo { get; set; } = null!;

    /// <summary>
    /// 关联的个人用户 ID。
    /// 同一用户最多保留一份未注销的司机档案；已注销档案可保留多条作为历史。
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 司机姓名。
    /// </summary>
    public string DriverName { get; set; } = null!;

    /// <summary>
    /// 司机账户状态：
    /// 1 正常
    /// 2 禁用
    /// 3 注销
    /// </summary>
    public DriverStatus DriverStatus { get; set; } = DriverStatus.Normal;

    /// <summary>
    /// 司机审核状态：
    /// 1 未提交
    /// 2 待审核
    /// 3 审核通过
    /// 4 审核拒绝
    /// </summary>
    public DriverAuditStatus AuditStatus { get; set; } = DriverAuditStatus.NotSubmitted;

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

    public User User { get; set; } = null!;

    public User? LastAuditedByUser { get; set; }

    public ICollection<DriverCertificate> Certificates { get; set; } = [];

    public ICollection<DriverAuditRecord> AuditRecords { get; set; } = [];

    /// <summary>
    /// 司机与车辆授权关系。
    /// </summary>
    public ICollection<DriverVehicle> DriverVehicles { get; set; } = [];
}