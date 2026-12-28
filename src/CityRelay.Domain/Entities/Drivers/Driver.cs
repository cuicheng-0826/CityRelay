using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Entities.Vehicles;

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
    /// 一个用户最多对应一个司机档案。
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 司机账户状态：
    /// 1 正常
    /// 2 禁用
    /// 3 注销
    /// </summary>
    public byte DriverStatus { get; set; } = 1;

    /// <summary>
    /// 司机审核状态：
    /// 1 未提交
    /// 2 待审核
    /// 3 审核通过
    /// 4 审核拒绝
    /// </summary>
    public byte AuditStatus { get; set; } = 1;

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

    public ICollection<DriverCertificate> Certificates { get; set; } = [];

    public ICollection<DriverAuditRecord> AuditRecords { get; set; } = [];

    /// <summary>
    /// 司机与车辆授权关系。
    /// </summary>
    public ICollection<DriverVehicle> DriverVehicles { get; set; } = [];
}