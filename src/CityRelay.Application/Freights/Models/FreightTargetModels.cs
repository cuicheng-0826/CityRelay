namespace CityRelay.Application.Freights.Models;

/// <summary>
/// 添加指定司机请求。
/// </summary>
public sealed class AddFreightTargetRequest
{
    /// <summary>
    /// 指定司机的司机档案主键。
    /// </summary>
    public long TargetDriverId { get; init; }
}

/// <summary>
/// 移除指定司机请求。
/// </summary>
public sealed class RemoveFreightTargetRequest
{
    public long TargetDriverId { get; init; }
}

/// <summary>
/// 指定司机列表项。
/// </summary>
public sealed class FreightTargetDto
{
    public long Id { get; init; }

    public long FreightId { get; init; }

    public long TargetDriverId { get; init; }

    public string? TargetDriverName { get; init; }

    public long CreatedByUserId { get; init; }

    public DateTime CreatedAt { get; init; }
}
