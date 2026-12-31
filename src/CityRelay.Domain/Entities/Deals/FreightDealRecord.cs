using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Deals;

/// <summary>
/// 成交操作历史表。
/// 对应数据库表：FreightDealRecords
/// </summary>
public class FreightDealRecord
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

    public FreightDeal Deal { get; set; } = null!;

    public User? OperatorUser { get; set; }
}
