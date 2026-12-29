using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Quotations;

/// <summary>
/// 司机报价主表。
/// 对应数据库表：Quotations
/// </summary>
public class Quotation
{
    public long Id { get; set; }

    public string QuotationNo { get; set; } = null!;

    public long FreightId { get; set; }

    public long DriverId { get; set; }

    public long VehicleId { get; set; }

    public int FreightVersion { get; set; }

    public decimal QuotationAmount { get; set; }

    public string CurrencyCode { get; set; } = "CNY";

    public string? QuotationRemark { get; set; }

    public QuotationStatus QuotationStatus { get; set; } = QuotationStatus.PendingShipperConfirmation;

    public int NegotiationRound { get; set; }

    public DateTime SubmittedAt { get; set; }

    public DateTime? LastNegotiatedAt { get; set; }

    public DateTime? AcceptedAt { get; set; }

    public DateTime? RejectedAt { get; set; }

    public DateTime? WithdrawnAt { get; set; }

    public DateTime? InvalidatedAt { get; set; }

    public string VehiclePlateNumberSnapshot { get; set; } = null!;

    public VehicleType VehicleTypeSnapshot { get; set; }

    public decimal? VehicleLengthSnapshot { get; set; }

    public decimal? VehicleLoadWeightSnapshot { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public Freight Freight { get; set; } = null!;

    public Driver Driver { get; set; } = null!;

    public Vehicle Vehicle { get; set; } = null!;

    public ICollection<QuotationRecord> Records { get; set; } = [];
}
