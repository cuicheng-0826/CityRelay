using CityRelay.Domain.Enums;

namespace CityRelay.Application.Audits.Models;

/// <summary>
/// 审计日志查询请求。
/// </summary>
public sealed class AuditLogQueryRequest
{
    /// <summary>
    /// 链路标识。
    /// </summary>
    public string? TraceId { get; init; }

    /// <summary>
    /// 操作主体用户 ID。
    /// </summary>
    public long? ActorUserId { get; init; }

    /// <summary>
    /// 操作人类型：1 普通用户、2 平台后台管理员、3 系统。
    /// </summary>
    public AuditOperatorType? ActorType { get; init; }

    /// <summary>
    /// 模块编码。
    /// </summary>
    public string? ModuleCode { get; init; }

    /// <summary>
    /// 操作编码。
    /// </summary>
    public string? ActionCode { get; init; }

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
    public AuditActionResult? ActionResult { get; init; }

    /// <summary>
    /// 发生时间下限（含）。
    /// </summary>
    public DateTime? CreatedFrom { get; init; }

    /// <summary>
    /// 发生时间上限（含）。
    /// </summary>
    public DateTime? CreatedTo { get; init; }

    public int PageNumber { get; init; } = 1;

    public int PageSize { get; init; } = 20;
}

/// <summary>
/// 审计日志记录。
/// </summary>
public sealed class AuditLogDto
{
    public long Id { get; init; }

    public string TraceId { get; init; } = string.Empty;

    public long? ActorUserId { get; init; }

    /// <summary>
    /// 1 普通用户、2 平台后台管理员、3 系统。
    /// </summary>
    public AuditOperatorType ActorType { get; init; }

    public string ModuleCode { get; init; } = string.Empty;

    public string ActionCode { get; init; } = string.Empty;

    public string? ResourceType { get; init; }

    public string? ResourceId { get; init; }

    /// <summary>
    /// 1 成功、2 失败。
    /// </summary>
    public AuditActionResult ActionResult { get; init; }

    public string? ClientIp { get; init; }

    public string? UserAgent { get; init; }

    public string? ActionSummary { get; init; }

    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// 审计日志分页查询结果。
/// </summary>
public sealed class AuditLogPageDto
{
    public IReadOnlyList<AuditLogDto> Items { get; init; }
        = Array.Empty<AuditLogDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}
