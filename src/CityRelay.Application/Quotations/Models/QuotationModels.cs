using CityRelay.Domain.Enums;

namespace CityRelay.Application.Quotations.Models;

/// <summary>
/// 司机提交报价请求。
/// </summary>
public class SubmitQuotationRequest
{
    /// <summary>
    /// 货源标识。
    /// </summary>
    public long FreightId { get; set; }

    /// <summary>
    /// 报价车辆标识。
    /// </summary>
    public long VehicleId { get; set; }

    /// <summary>
    /// 报价金额，必须大于零。
    /// </summary>
    public decimal QuotationAmount { get; set; }

    /// <summary>
    /// 报价备注。
    /// </summary>
    public string? QuotationRemark { get; set; }
}

/// <summary>
/// 司机修改报价金额请求。
/// </summary>
public class ModifyQuotationAmountRequest
{
    /// <summary>
    /// 修改后的报价金额，必须大于零。
    /// </summary>
    public decimal QuotationAmount { get; set; }

    /// <summary>
    /// 修改说明。
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 货主发起议价请求。
/// </summary>
public class ProposeNegotiationRequest
{
    /// <summary>
    /// 货主提出的议价金额，必须大于零。
    /// </summary>
    public decimal ProposedAmount { get; set; }

    /// <summary>
    /// 议价说明。
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 司机还价请求。
/// </summary>
public class CounterOfferRequest
{
    /// <summary>
    /// 司机提出的新金额，必须大于零。
    /// </summary>
    public decimal ProposedAmount { get; set; }

    /// <summary>
    /// 还价说明。
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 货主拒绝报价请求。
/// </summary>
public class RejectQuotationRequest
{
    /// <summary>
    /// 拒绝原因。
    /// </summary>
    public string? Reason { get; set; }
}

/// <summary>
/// 报价详情。
/// </summary>
public class QuotationDto
{
    public long Id { get; set; }

    public string QuotationNo { get; set; } = null!;

    public long FreightId { get; set; }

    public long DriverId { get; set; }

    public long VehicleId { get; set; }

    public int FreightVersion { get; set; }

    public decimal QuotationAmount { get; set; }

    public string CurrencyCode { get; set; } = null!;

    public string? QuotationRemark { get; set; }

    public QuotationStatus QuotationStatus { get; set; }

    public int NegotiationRound { get; set; }

    public bool IsActive { get; set; }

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

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// 报价历史记录。
/// </summary>
public class QuotationRecordDto
{
    public long Id { get; set; }

    public string RecordNo { get; set; } = null!;

    public long QuotationId { get; set; }

    public int SequenceNumber { get; set; }

    public int FreightVersion { get; set; }

    public QuotationActionType ActionType { get; set; }

    public decimal? PreviousAmount { get; set; }

    public decimal? CurrentAmount { get; set; }

    public byte? PreviousStatus { get; set; }

    public byte? CurrentStatus { get; set; }

    public long? OperatorUserId { get; set; }

    public OperatorType OperatorType { get; set; }

    public string? Remark { get; set; }

    public DateTime CreatedAt { get; set; }
}
