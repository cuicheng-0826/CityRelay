using CityRelay.Application.Audits;
using CityRelay.Application.Audits.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Audits;

/// <summary>
/// 审计日志查询服务（DB13）。
/// </summary>
public sealed class AuditLogService : IAuditLogService
{
    private readonly CityRelayDbContext _dbContext;
    private readonly AuditLogWriter _auditLogWriter;

    public AuditLogService(
        CityRelayDbContext dbContext,
        AuditLogWriter auditLogWriter)
    {
        _dbContext = dbContext;
        _auditLogWriter = auditLogWriter;
    }

    public async Task<AuditLogPageDto> QueryAsync(
        long operatorUserId,
        AuditLogQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.PageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageNumber),
                "页码必须大于等于 1。");
        }

        if (request.PageSize < 1 || request.PageSize > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageSize),
                "每页数量必须在 1 到 100 之间。");
        }

        ValidateOptionalEnum(request.ActorType);
        ValidateOptionalEnum(request.ActionResult);

        if (request.CreatedFrom.HasValue &&
            request.CreatedTo.HasValue &&
            request.CreatedFrom.Value > request.CreatedTo.Value)
        {
            throw new ArgumentException("查询开始时间不能晚于结束时间。");
        }

        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            operatorUserId,
            cancellationToken);

        var authorized = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            operatorUserId,
            PlatformPermissionCodes.AuditLogView,
            cancellationToken);

        if (!authorized)
        {
            await _auditLogWriter.WriteAsync(
                new AuditLogEntry
                {
                    ActorUserId = operatorUserId,
                    ActorType = AuditOperatorType.NormalUser,
                    ModuleCode = AuditLogCodes.Modules.AuditLog,
                    ActionCode = AuditLogCodes.Actions.AuditLogQuery,
                    ResourceType = AuditLogCodes.ResourceTypes.AuditLog,
                    ActionResult = AuditActionResult.Failure,
                    ActionSummary = "无权查询审计日志，已拒绝。"
                },
                cancellationToken);

            throw new UnauthorizedAccessException("无权查询审计日志。");
        }

        var query = _dbContext.AuditLogs.AsNoTracking();

        var traceId = NormalizeFilter(request.TraceId);
        if (traceId is not null)
        {
            query = query.Where(x => x.TraceId == traceId);
        }

        if (request.ActorUserId.HasValue)
        {
            query = query.Where(x => x.ActorUserId == request.ActorUserId.Value);
        }

        if (request.ActorType.HasValue)
        {
            query = query.Where(x => x.ActorType == request.ActorType.Value);
        }

        var moduleCode = NormalizeFilter(request.ModuleCode);
        if (moduleCode is not null)
        {
            query = query.Where(x => x.ModuleCode == moduleCode);
        }

        var actionCode = NormalizeFilter(request.ActionCode);
        if (actionCode is not null)
        {
            query = query.Where(x => x.ActionCode == actionCode);
        }

        var resourceType = NormalizeFilter(request.ResourceType);
        if (resourceType is not null)
        {
            query = query.Where(x => x.ResourceType == resourceType);
        }

        var resourceId = NormalizeFilter(request.ResourceId);
        if (resourceId is not null)
        {
            query = query.Where(x => x.ResourceId == resourceId);
        }

        if (request.ActionResult.HasValue)
        {
            query = query.Where(x => x.ActionResult == request.ActionResult.Value);
        }

        if (request.CreatedFrom.HasValue)
        {
            var from = request.CreatedFrom.Value;
            query = query.Where(x => x.CreatedAt >= from);
        }

        if (request.CreatedTo.HasValue)
        {
            var to = request.CreatedTo.Value;
            query = query.Where(x => x.CreatedAt <= to);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new AuditLogDto
            {
                Id = x.Id,
                TraceId = x.TraceId,
                ActorUserId = x.ActorUserId,
                ActorType = x.ActorType,
                ModuleCode = x.ModuleCode,
                ActionCode = x.ActionCode,
                ResourceType = x.ResourceType,
                ResourceId = x.ResourceId,
                ActionResult = x.ActionResult,
                ClientIp = x.ClientIp,
                UserAgent = x.UserAgent,
                ActionSummary = x.ActionSummary,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new AuditLogPageDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    private static void ValidateOptionalEnum<TEnum>(TEnum? value)
        where TEnum : struct, Enum
    {
        if (value.HasValue && !Enum.IsDefined(value.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "筛选枚举取值非法。");
        }
    }

    private static string? NormalizeFilter(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
