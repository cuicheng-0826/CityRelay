using CityRelay.Domain.Entities.Users;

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

    public byte AuditAction { get; set; }

    public byte? PreviousAuditStatus { get; set; }

    public byte CurrentAuditStatus { get; set; }

    public string? AuditRemark { get; set; }

    public long? OperatorUserId { get; set; }

    public byte OperatorType { get; set; }

    public DateTime CreatedAt { get; set; }

    public Freight Freight { get; set; } = null!;

    public User? OperatorUser { get; set; }
}
