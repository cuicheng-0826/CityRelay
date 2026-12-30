using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Quotations;

/// <summary>
/// 报价操作历史表。
/// 对应数据库表：QuotationRecords
/// </summary>
public class QuotationRecord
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

    public Quotation Quotation { get; set; } = null!;

    public User? OperatorUser { get; set; }
}
