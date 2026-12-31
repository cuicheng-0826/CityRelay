using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Freights;

/// <summary>
/// 货源审核历史表。
/// 对应数据库表：FreightAuditRecords
/// </summary>
public class FreightAuditRecord
{
    public long Id { get; set; }

    public string AuditRecordNo { get; set; } = null!;

    public long FreightId { get; set; }

    public int FreightVersion { get; set; }

    public AuditActionType AuditAction { get; set; }

    public FreightAuditStatus? PreviousAuditStatus { get; set; }

    public FreightAuditStatus CurrentAuditStatus { get; set; }

    public string? AuditRemark { get; set; }

    public long? OperatorUserId { get; set; }

    public AuditOperatorType OperatorType { get; set; }

    public DateTime CreatedAt { get; set; }

    public Freight Freight { get; set; } = null!;

    public User? OperatorUser { get; set; }
}
