using CityRelay.Domain.Enums;

namespace CityRelay.Application.Freights.Models;

/// <summary>
/// 货源审核记录 DTO。
/// </summary>
public sealed class FreightAuditRecordDto
{
    public long Id { get; init; }

    public string AuditRecordNo { get; init; } = string.Empty;

    public long FreightId { get; init; }

    public int FreightVersion { get; init; }

    public AuditActionType AuditAction { get; init; }

    public FreightAuditStatus? PreviousAuditStatus { get; init; }

    public FreightAuditStatus CurrentAuditStatus { get; init; }

    public string? AuditRemark { get; init; }

    public long? OperatorUserId { get; init; }

    public AuditOperatorType OperatorType { get; init; }

    public DateTime CreatedAt { get; init; }
}
