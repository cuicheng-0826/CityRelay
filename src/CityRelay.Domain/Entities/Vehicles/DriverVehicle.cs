using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Vehicles;

/// <summary>
/// 司机与车辆之间的授权关系。
/// 对应数据库表：DriverVehicles
/// </summary>
public class DriverVehicle
{
    public long Id { get; set; }

    public long DriverId { get; set; }

    public long VehicleId { get; set; }

    /// <summary>
    /// 授权类型：
    /// 1 本人车辆使用
    /// 2 车主授权使用
    /// </summary>
    public byte AuthorizationType { get; set; }

    /// <summary>
    /// 授权状态：
    /// 具体状态转换应由授权业务服务控制。
    /// </summary>
    public DriverVehicleAuthorizationStatus AuthorizationStatus { get; set; }
        = DriverVehicleAuthorizationStatus.Active;

    /// <summary>
    /// 授权开始时间（UTC）。
    /// </summary>
    public DateTime StartAt { get; set; }

    /// <summary>
    /// 授权结束时间（UTC）。
    /// NULL 表示没有预设结束时间。
    /// </summary>
    public DateTime? EndAt { get; set; }

    /// <summary>
    /// 授权操作人用户 ID。
    /// </summary>
    public long AuthorizedByUserId { get; set; }

    /// <summary>
    /// 授权确认时间（UTC）。
    /// </summary>
    public DateTime AuthorizedAt { get; set; }

    /// <summary>
    /// 撤销操作人用户 ID。
    /// </summary>
    public long? RevokedByUserId { get; set; }

    /// <summary>
    /// 撤销时间（UTC）。
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// 撤销原因。
    /// </summary>
    public string? RevocationReason { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public Driver Driver { get; set; } = null!;

    public Vehicle Vehicle { get; set; } = null!;

    public User AuthorizedByUser { get; set; } = null!;

    public User? RevokedByUser { get; set; }
}