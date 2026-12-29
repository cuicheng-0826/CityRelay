using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Users;

namespace CityRelay.Domain.Entities.Freights;

/// <summary>
/// 货源指定司机表。
/// 对应数据库表：FreightTargets
/// </summary>
public class FreightTarget
{
    public long Id { get; set; }

    public long FreightId { get; set; }

    public long TargetDriverId { get; set; }

    public long CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public Freight Freight { get; set; } = null!;

    public Driver TargetDriver { get; set; } = null!;

    public User CreatedByUser { get; set; } = null!;
}
