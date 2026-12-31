using CityRelay.Domain.Enums;

namespace CityRelay.Infrastructure.Services.Audits;

/// <summary>
/// 待写入的审计日志条目。
/// TraceId、ClientIp、UserAgent 与发生时间由 <see cref="AuditLogWriter"/> 统一填充。
/// </summary>
public sealed class AuditLogEntry
{
    /// <summary>
    /// 操作主体用户 ID；系统操作为 null。
    /// </summary>
    public long? ActorUserId { get; init; }

    /// <summary>
    /// 操作人类型：1 普通用户、2 平台后台管理员、3 系统。
    /// </summary>
    public AuditOperatorType ActorType { get; init; }

    /// <summary>
    /// 模块编码，建议引用 AuditLogCodes.Modules。
    /// </summary>
    public string ModuleCode { get; init; } = string.Empty;

    /// <summary>
    /// 操作编码，建议引用 AuditLogCodes.Actions。
    /// </summary>
    public string ActionCode { get; init; } = string.Empty;

    /// <summary>
    /// 资源类型。
    /// </summary>
    public string? ResourceType { get; init; }

    /// <summary>
    /// 资源 ID 或业务编号。
    /// </summary>
    public string? ResourceId { get; init; }

    /// <summary>
    /// 操作结果：1 成功、2 失败。
    /// </summary>
    public AuditActionResult ActionResult { get; init; } = AuditActionResult.Success;

    /// <summary>
    /// 脱敏操作摘要；写入前会再次执行敏感信息过滤与长度截断。
    /// </summary>
    public string? ActionSummary { get; init; }
}
