using CityRelay.Application.Common;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using CityRelay.Infrastructure.Persistence;

namespace CityRelay.Infrastructure.Services.Audits;

/// <summary>
/// 审计日志写入器（DB13）。
/// </summary>
/// <remarks>
/// 两种写入方式：
/// 1. <see cref="Add"/>：把审计日志加入当前 DbContext 跟踪，
///    由调用方随业务变更在同一次 SaveChanges / 事务中保存，保证业务与审计原子一致；
/// 2. <see cref="WriteAsync"/>：独立保存一条审计日志，仅用于无其他挂起变更的场景（如失败审计）。
/// 审计日志只新增，<see cref="CityRelayDbContext"/> 会拒绝任何修改或删除审计日志的保存操作。
/// </remarks>
public sealed class AuditLogWriter
{
    private readonly CityRelayDbContext _dbContext;
    private readonly IRequestContext _requestContext;

    public AuditLogWriter(
        CityRelayDbContext dbContext,
        IRequestContext requestContext)
    {
        _dbContext = dbContext;
        _requestContext = requestContext;
    }

    /// <summary>
    /// 构造审计日志实体并加入当前 DbContext 跟踪，随调用方保存一并写入。
    /// </summary>
    public AuditLog Add(AuditLogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        AuditLogRules.ValidateActor(entry.ActorType, entry.ActorUserId);

        if (!Enum.IsDefined(entry.ActionResult))
        {
            throw new ArgumentOutOfRangeException(
                nameof(entry.ActionResult),
                "操作结果取值非法。");
        }

        var moduleCode = AuditLogRules.ValidateCode(
            entry.ModuleCode,
            AuditLogRules.ModuleCodeMaxLength,
            nameof(entry.ModuleCode));

        var actionCode = AuditLogRules.ValidateCode(
            entry.ActionCode,
            AuditLogRules.ActionCodeMaxLength,
            nameof(entry.ActionCode));

        var log = new AuditLog
        {
            TraceId = AuditLogRules.NormalizeTraceId(_requestContext.TraceId),
            ActorUserId = entry.ActorUserId,
            ActorType = entry.ActorType,
            ModuleCode = moduleCode,
            ActionCode = actionCode,
            ResourceType = AuditLogRules.NormalizeOptionalText(
                entry.ResourceType,
                AuditLogRules.ResourceTypeMaxLength),
            ResourceId = AuditLogRules.NormalizeOptionalText(
                entry.ResourceId,
                AuditLogRules.ResourceIdMaxLength),
            ActionResult = entry.ActionResult,
            ClientIp = AuditLogRules.NormalizeOptionalText(
                _requestContext.ClientIp,
                AuditLogRules.ClientIpMaxLength),
            UserAgent = AuditLogRules.NormalizeOptionalText(
                _requestContext.UserAgent,
                AuditLogRules.UserAgentMaxLength),
            ActionSummary = AuditLogRules.SanitizeSummary(entry.ActionSummary),
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.AuditLogs.Add(log);

        return log;
    }

    /// <summary>
    /// 独立写入并保存一条审计日志。
    /// 仅用于当前 DbContext 没有其他待保存变更的场景。
    /// </summary>
    public async Task WriteAsync(
        AuditLogEntry entry,
        CancellationToken cancellationToken = default)
    {
        Add(entry);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
