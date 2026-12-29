using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Entities.Quotations;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Deals;

/// <summary>
/// 撮合成交主表。
/// 对应数据库表：FreightDeals
/// </summary>
public class FreightDeal
{
    public long Id { get; set; }

    public string DealNo { get; set; } = null!;

    public long FreightId { get; set; }

    public long QuotationId { get; set; }

    public long PublisherUserId { get; set; }

    public long DriverId { get; set; }

    public long VehicleId { get; set; }

    public int FreightVersion { get; set; }

    public decimal DealAmount { get; set; }

    public string CurrencyCode { get; set; } = "CNY";

    public FreightDealStatus DealStatus { get; set; } = FreightDealStatus.Active;

    public string? DealRemark { get; set; }

    public DateTime AcceptedAt { get; set; }

    public long? CloseRequestedByUserId { get; set; }

    public DateTime? CloseRequestedAt { get; set; }

    public string? CloseRequestReason { get; set; }

    public DateTime? ClosedAt { get; set; }

    public long? ClosedByUserId { get; set; }

    public string? CloseReason { get; set; }

    public string FreightTitleSnapshot { get; set; } = null!;

    public string CargoNameSnapshot { get; set; } = null!;

    public string? CargoDescriptionSnapshot { get; set; }

    public decimal? WeightSnapshot { get; set; }

    public byte? WeightUnitSnapshot { get; set; }

    public decimal? VolumeSnapshot { get; set; }

    public byte? VolumeUnitSnapshot { get; set; }

    public decimal? QuantitySnapshot { get; set; }

    public byte? QuantityUnitSnapshot { get; set; }

    public string OriginProvinceCodeSnapshot { get; set; } = null!;

    public string OriginCityCodeSnapshot { get; set; } = null!;

    public string? OriginDistrictCodeSnapshot { get; set; }

    public byte[]? OriginAddressCiphertextSnapshot { get; set; }

    public string DestinationProvinceCodeSnapshot { get; set; } = null!;

    public string DestinationCityCodeSnapshot { get; set; } = null!;

    public string? DestinationDistrictCodeSnapshot { get; set; }

    public byte[]? DestinationAddressCiphertextSnapshot { get; set; }

    public FreightLoadingTimeType LoadingTimeTypeSnapshot { get; set; }

    public DateTime? LoadingStartAtSnapshot { get; set; }

    public DateTime? LoadingEndAtSnapshot { get; set; }

    public VehicleType? RequiredVehicleTypeSnapshot { get; set; }

    public string VehiclePlateNumberSnapshot { get; set; } = null!;

    public VehicleType VehicleTypeSnapshot { get; set; }

    public decimal? VehicleLengthSnapshot { get; set; }

    public decimal? VehicleLoadWeightSnapshot { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public Freight Freight { get; set; } = null!;

    public Quotation Quotation { get; set; } = null!;

    public User Publisher { get; set; } = null!;

    public Driver Driver { get; set; } = null!;

    public Vehicle Vehicle { get; set; } = null!;

    public User? CloseRequestedByUser { get; set; }

    public User? ClosedByUser { get; set; }

    public ICollection<FreightDealRecord> Records { get; set; } = [];
}
