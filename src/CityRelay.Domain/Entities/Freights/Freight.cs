using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Freights;

/// <summary>
/// 货源主表。
/// 对应数据库表：Freights
/// </summary>
public class Freight
{
    public long Id { get; set; }

    public string FreightNo { get; set; } = null!;

    public long PublisherUserId { get; set; }

    public string FreightTitle { get; set; } = null!;

    public string CargoName { get; set; } = null!;

    public string? CargoDescription { get; set; }

    /// <summary>
    /// 货物类型（选填文本）。
    /// </summary>
    public string? CargoType { get; set; }

    public decimal? Weight { get; set; }

    public byte? WeightUnit { get; set; }

    public decimal? Volume { get; set; }

    public byte? VolumeUnit { get; set; }

    public decimal? Quantity { get; set; }

    public byte? QuantityUnit { get; set; }

    public string OriginProvinceCode { get; set; } = null!;

    public string OriginCityCode { get; set; } = null!;

    public string? OriginDistrictCode { get; set; }

    public byte[]? OriginAddressCiphertext { get; set; }

    public string DestinationProvinceCode { get; set; } = null!;

    public string DestinationCityCode { get; set; } = null!;

    public string? DestinationDistrictCode { get; set; }

    public byte[]? DestinationAddressCiphertext { get; set; }

    public string? LoadingContactName { get; set; }

    public byte[]? LoadingContactPhoneCiphertext { get; set; }

    public string? UnloadingContactName { get; set; }

    public byte[]? UnloadingContactPhoneCiphertext { get; set; }

    public FreightLoadingTimeType LoadingTimeType { get; set; }

    public DateTime? LoadingStartAt { get; set; }

    public DateTime? LoadingEndAt { get; set; }

    public VehicleType? RequiredVehicleType { get; set; }

    public decimal? RequiredVehicleLength { get; set; }

    public decimal? RequiredLoadWeight { get; set; }

    public FreightPricingType PricingType { get; set; }

    public decimal? ExpectedPrice { get; set; }

    public string CurrencyCode { get; set; } = "CNY";

    public FreightVisibilityType VisibilityType { get; set; } = FreightVisibilityType.Public;

    public FreightStatus FreightStatus { get; set; } = FreightStatus.Draft;

    public FreightAuditStatus AuditStatus { get; set; } = FreightAuditStatus.NotSubmitted;

    public int FreightVersion { get; set; } = 1;

    public string? LastAuditRemark { get; set; }

    public long? LastAuditedByUserId { get; set; }

    public DateTime? LastAuditedAt { get; set; }

    public DateTime? PublishedAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public User Publisher { get; set; } = null!;

    public User? LastAuditedByUser { get; set; }

    public ICollection<FreightTarget> Targets { get; set; } = [];

    public ICollection<FreightAttachment> Attachments { get; set; } = [];

    public ICollection<FreightAuditRecord> AuditRecords { get; set; } = [];
}
