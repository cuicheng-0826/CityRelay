using CityRelay.Domain.Enums;

namespace CityRelay.Application.Freights.Models;

/// <summary>
/// 发布货源请求。
/// </summary>
public sealed class CreateFreightRequest
{
    public string FreightTitle { get; init; } = string.Empty;

    public string CargoName { get; init; } = string.Empty;

    public string? CargoDescription { get; init; }

    public string? CargoType { get; init; }

    public decimal? Weight { get; init; }

    public byte? WeightUnit { get; init; }

    public decimal? Volume { get; init; }

    public byte? VolumeUnit { get; init; }

    public decimal? Quantity { get; init; }

    public byte? QuantityUnit { get; init; }

    public string OriginProvinceCode { get; init; } = string.Empty;

    public string OriginCityCode { get; init; } = string.Empty;

    public string? OriginDistrictCode { get; init; }

    public string? OriginAddress { get; init; }

    public string DestinationProvinceCode { get; init; } = string.Empty;

    public string DestinationCityCode { get; init; } = string.Empty;

    public string? DestinationDistrictCode { get; init; }

    public string? DestinationAddress { get; init; }

    public string? LoadingContactName { get; init; }

    public string? LoadingContactPhone { get; init; }

    public string? UnloadingContactName { get; init; }

    public string? UnloadingContactPhone { get; init; }

    public FreightLoadingTimeType LoadingTimeType { get; init; }

    public DateTime? LoadingStartAt { get; init; }

    public DateTime? LoadingEndAt { get; init; }

    public VehicleType? RequiredVehicleType { get; init; }

    public decimal? RequiredVehicleLength { get; init; }

    public decimal? RequiredLoadWeight { get; init; }

    public FreightPricingType PricingType { get; init; }

    public decimal? ExpectedPrice { get; init; }

    public string? CurrencyCode { get; init; }

    public FreightVisibilityType VisibilityType { get; init; }

    public DateTime? ExpiresAt { get; init; }
}

/// <summary>
/// 修改货源请求。
/// </summary>
public sealed class UpdateFreightRequest
{
    public string FreightTitle { get; init; } = string.Empty;

    public string CargoName { get; init; } = string.Empty;

    public string? CargoDescription { get; init; }

    public string? CargoType { get; init; }

    public decimal? Weight { get; init; }

    public byte? WeightUnit { get; init; }

    public decimal? Volume { get; init; }

    public byte? VolumeUnit { get; init; }

    public decimal? Quantity { get; init; }

    public byte? QuantityUnit { get; init; }

    public string OriginProvinceCode { get; init; } = string.Empty;

    public string OriginCityCode { get; init; } = string.Empty;

    public string? OriginDistrictCode { get; init; }

    public string? OriginAddress { get; init; }

    public string DestinationProvinceCode { get; init; } = string.Empty;

    public string DestinationCityCode { get; init; } = string.Empty;

    public string? DestinationDistrictCode { get; init; }

    public string? DestinationAddress { get; init; }

    public string? LoadingContactName { get; init; }

    public string? LoadingContactPhone { get; init; }

    public string? UnloadingContactName { get; init; }

    public string? UnloadingContactPhone { get; init; }

    public FreightLoadingTimeType LoadingTimeType { get; init; }

    public DateTime? LoadingStartAt { get; init; }

    public DateTime? LoadingEndAt { get; init; }

    public VehicleType? RequiredVehicleType { get; init; }

    public decimal? RequiredVehicleLength { get; init; }

    public decimal? RequiredLoadWeight { get; init; }

    public FreightPricingType PricingType { get; init; }

    public decimal? ExpectedPrice { get; init; }

    public string? CurrencyCode { get; init; }

    public FreightVisibilityType VisibilityType { get; init; }

    public DateTime? ExpiresAt { get; init; }

    /// <summary>
    /// 乐观并发令牌。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 货源详情 DTO。
/// 敏感字段按权限返回，无权查看时为 null。
/// </summary>
public sealed class FreightDto
{
    public long Id { get; init; }

    public string FreightNo { get; init; } = string.Empty;

    public long PublisherUserId { get; init; }

    public string FreightTitle { get; init; } = string.Empty;

    public string CargoName { get; init; } = string.Empty;

    public string? CargoDescription { get; init; }

    public string? CargoType { get; init; }

    public decimal? Weight { get; init; }

    public byte? WeightUnit { get; init; }

    public decimal? Volume { get; init; }

    public byte? VolumeUnit { get; init; }

    public decimal? Quantity { get; init; }

    public byte? QuantityUnit { get; init; }

    public string OriginProvinceCode { get; init; } = string.Empty;

    public string OriginCityCode { get; init; } = string.Empty;

    public string? OriginDistrictCode { get; init; }

    /// <summary>
    /// 起点详细地址明文，无权查看时为 null。
    /// </summary>
    public string? OriginAddress { get; init; }

    public string DestinationProvinceCode { get; init; } = string.Empty;

    public string DestinationCityCode { get; init; } = string.Empty;

    public string? DestinationDistrictCode { get; init; }

    /// <summary>
    /// 终点详细地址明文，无权查看时为 null。
    /// </summary>
    public string? DestinationAddress { get; init; }

    public string? LoadingContactName { get; init; }

    /// <summary>
    /// 装货联系电话明文，无权查看时为 null。
    /// </summary>
    public string? LoadingContactPhone { get; init; }

    public string? UnloadingContactName { get; init; }

    /// <summary>
    /// 卸货联系电话明文，无权查看时为 null。
    /// </summary>
    public string? UnloadingContactPhone { get; init; }

    public FreightLoadingTimeType LoadingTimeType { get; init; }

    public DateTime? LoadingStartAt { get; init; }

    public DateTime? LoadingEndAt { get; init; }

    public VehicleType? RequiredVehicleType { get; init; }

    public decimal? RequiredVehicleLength { get; init; }

    public decimal? RequiredLoadWeight { get; init; }

    public FreightPricingType PricingType { get; init; }

    public decimal? ExpectedPrice { get; init; }

    public string CurrencyCode { get; init; } = "CNY";

    public FreightVisibilityType VisibilityType { get; init; }

    public FreightStatus FreightStatus { get; init; }

    public FreightAuditStatus AuditStatus { get; init; }

    public int FreightVersion { get; init; }

    public string? LastAuditRemark { get; init; }

    public long? LastAuditedByUserId { get; init; }

    public DateTime? LastAuditedAt { get; init; }

    public DateTime? PublishedAt { get; init; }

    public DateTime? ExpiresAt { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 货源列表项 DTO，不含任何敏感明文。
/// </summary>
public sealed class FreightListItemDto
{
    public long Id { get; init; }

    public string FreightNo { get; init; } = string.Empty;

    public string FreightTitle { get; init; } = string.Empty;

    public string CargoName { get; init; } = string.Empty;

    public string OriginProvinceCode { get; init; } = string.Empty;

    public string OriginCityCode { get; init; } = string.Empty;

    public string DestinationProvinceCode { get; init; } = string.Empty;

    public string DestinationCityCode { get; init; } = string.Empty;

    public FreightLoadingTimeType LoadingTimeType { get; init; }

    public FreightPricingType PricingType { get; init; }

    public decimal? ExpectedPrice { get; init; }

    public string CurrencyCode { get; init; } = "CNY";

    public FreightVisibilityType VisibilityType { get; init; }

    public FreightStatus FreightStatus { get; init; }

    public FreightAuditStatus AuditStatus { get; init; }

    public int FreightVersion { get; init; }

    public DateTime? PublishedAt { get; init; }

    public DateTime? ExpiresAt { get; init; }

    /// <summary>
    /// 是否为当前浏览者的指定司机货源。
    /// 用于公开并指定司机优先模式下的优先展示。
    /// </summary>
    public bool IsAssignedDriver { get; init; }
}

/// <summary>
/// 货源分页结果。
/// </summary>
public sealed class FreightPageDto
{
    public IReadOnlyList<FreightListItemDto> Items { get; init; } = [];

    public int TotalCount { get; init; }

    public int PageIndex { get; init; }

    public int PageSize { get; init; }
}

/// <summary>
/// 货源状态变更请求。
/// </summary>
public sealed class ChangeFreightStatusRequest
{
    /// <summary>
    /// 目标状态：暂停、恢复、下架、置过期。
    /// </summary>
    public FreightStatus TargetStatus { get; init; }

    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 货源浏览查询条件。
/// </summary>
public sealed class BrowseFreightQuery
{
    public string? OriginProvinceCode { get; init; }

    public string? OriginCityCode { get; init; }

    public string? DestinationProvinceCode { get; init; }

    public string? DestinationCityCode { get; init; }

    public FreightLoadingTimeType? LoadingTimeType { get; init; }

    public FreightPricingType? PricingType { get; init; }

    public VehicleType? RequiredVehicleType { get; init; }

    public int PageIndex { get; init; } = 1;

    public int PageSize { get; init; } = 20;
}
