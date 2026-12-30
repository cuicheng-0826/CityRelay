using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Infrastructure;

/// <summary>
/// 系统操作审计日志。
/// 对应数据库表：AuditLogs
/// </summary>
public class AuditLog
{
    public long Id { get; set; }

    public string TraceId { get; set; } = null!;

    public long? ActorUserId { get; set; }

    public AuditOperatorType ActorType { get; set; }

    public string ModuleCode { get; set; } = null!;

    public string ActionCode { get; set; } = null!;

    public string? ResourceType { get; set; }

    public string? ResourceId { get; set; }

    public AuditActionResult ActionResult { get; set; }

    public string? ClientIp { get; set; }

    public string? UserAgent { get; set; }

    public string? ActionSummary { get; set; }

    public DateTime CreatedAt { get; set; }

    public User? ActorUser { get; set; }
}
