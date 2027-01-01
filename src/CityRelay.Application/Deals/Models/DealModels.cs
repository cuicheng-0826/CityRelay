using CityRelay.Domain.Enums;

namespace CityRelay.Application.Deals.Models;

/// <summary>
/// 申请解除成交请求。
/// </summary>
public class RequestDealCloseRequest
{
    /// <summary>
    /// 解除原因，必填。
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// 备注，可选。
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 确认解除成交请求。
/// </summary>
public class ConfirmDealCloseRequest
{
    /// <summary>
    /// 确认解除原因，必填，写入关闭原因。
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// 备注，可选。
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 拒绝解除成交请求。
/// </summary>
public class RejectDealCloseRequest
{
    /// <summary>
    /// 拒绝原因，必填。
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// 备注，可选。
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 管理员取消成交请求。
/// </summary>
public class CancelDealRequest
{
    /// <summary>
    /// 取消原因，必填，写入关闭原因。
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// 备注，可选。
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 成交解除人工审核开关状态。
/// </summary>
public class DealCloseAuditToggleStateDto
{
    /// <summary>
    /// 是否启用人工审核。false（默认）时申请解除后自动确认解除。
    /// </summary>
    public bool ManualAuditEnabled { get; set; }

    /// <summary>
    /// 当前待人工审核（解除处理中）的成交数量。
    /// </summary>
    public int PendingCount { get; set; }
}

/// <summary>
/// 一键自动确认待审核成交解除申请结果。
/// </summary>
public class AutoConfirmPendingDealsResultDto
{
    /// <summary>
    /// 本次自动确认解除的成交数量。
    /// </summary>
    public int ConfirmedCount { get; set; }
}

/// <summary>
/// 成交记录详情。
/// </summary>
public class FreightDealDto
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

    public string CurrencyCode { get; set; } = null!;

    public FreightDealStatus DealStatus { get; set; }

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
}

/// <summary>
/// 成交操作历史记录。
/// </summary>
public class FreightDealRecordDto
{
    public long Id { get; set; }

    public string RecordNo { get; set; } = null!;

    public long DealId { get; set; }

    public int SequenceNumber { get; set; }

    public FreightDealActionType ActionType { get; set; }

    public FreightDealStatus? PreviousDealStatus { get; set; }

    public FreightDealStatus CurrentDealStatus { get; set; }

    public long? OperatorUserId { get; set; }

    public OperatorType OperatorType { get; set; }

    public string? Reason { get; set; }

    public string? Remark { get; set; }

    public DateTime CreatedAt { get; set; }
}
