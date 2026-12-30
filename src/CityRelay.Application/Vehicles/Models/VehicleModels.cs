using CityRelay.Domain.Enums;

namespace CityRelay.Application.Vehicles.Models;

/// <summary>
/// 新增车辆请求。
/// </summary>
public sealed class CreateVehicleRequest
{
    public string PlateNumber { get; init; } = string.Empty;

    public VehicleType VehicleType { get; init; }

    public decimal? VehicleLength { get; init; }

    public decimal? LoadWeight { get; init; }
}

/// <summary>
/// 修改车辆请求。
/// </summary>
public sealed class UpdateVehicleRequest
{
    public string PlateNumber { get; init; } = string.Empty;

    public VehicleType VehicleType { get; init; }

    public decimal? VehicleLength { get; init; }

    public decimal? LoadWeight { get; init; }

    /// <summary>
    /// 修改前读取到的 RowVersion。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 车辆查询结果。
/// </summary>
public sealed class VehicleDto
{
    public long Id { get; init; }

    public string VehicleNo { get; init; } = string.Empty;

    public long OwnerUserId { get; init; }

    public string PlateNumber { get; init; } = string.Empty;

    public VehicleType VehicleType { get; init; }

    public decimal? VehicleLength { get; init; }

    public decimal? LoadWeight { get; init; }

    public VehicleStatus VehicleStatus { get; init; }

    public VehicleAuditStatus AuditStatus { get; init; }

    public string? LastAuditRemark { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 分页查询结果。
/// </summary>
public sealed class VehiclePageDto
{
    public IReadOnlyList<VehicleDto> Items { get; init; }
        = Array.Empty<VehicleDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}