using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Audits;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Freights;

/// <summary>
/// 货源资料审核服务实现（DB06）。
/// 审核通过与拒绝、待审核分页查询要求操作人持有 FREIGHT_AUDIT 权限。
/// </summary>
public sealed class FreightAuditService : IFreightAuditService
{
    private const int MaxPageSize = 100;

    private readonly CityRelayDbContext _dbContext;
    private readonly AuditLogWriter _auditLogWriter;

    public FreightAuditService(
        CityRelayDbContext dbContext,
        AuditLogWriter auditLogWriter)
    {
        _dbContext = dbContext;
        _auditLogWriter = auditLogWriter;
    }

    public async Task SubmitAsync(
        long publisherUserId,
        long freightId,
        SubmitFreightAuditRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        var freight = await _dbContext.Freights
            .SingleOrDefaultAsync(
                x => x.Id == freightId && x.PublisherUserId == publisherUserId,
                cancellationToken);

        if (freight is null)
        {
            throw new KeyNotFoundException("货源不存在或无权操作。");
        }

        if (freight.AuditStatus is not (FreightAuditStatus.NotSubmitted
            or FreightAuditStatus.Rejected))
        {
            throw new InvalidOperationException(
                "只有未提交或已拒绝的货源才能提交审核。");
        }

        if (freight.FreightStatus == FreightStatus.Dealed)
        {
            throw new InvalidOperationException("已成交货源不能提交审核。");
        }

        if (freight.VisibilityType == FreightVisibilityType.AssignedDriversOnly)
        {
            var hasTarget = await _dbContext.FreightTargets
                .AnyAsync(
                    x => x.FreightId == freightId,
                    cancellationToken);

            if (!hasTarget)
            {
                throw new InvalidOperationException(
                    "指定司机可见的货源必须至少指定一位司机。");
            }
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        var previousStatus = freight.AuditStatus;
        var now = DateTime.UtcNow;

        _dbContext.Entry(freight)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        freight.AuditStatus = FreightAuditStatus.Pending;
        freight.FreightStatus = FreightStatus.PendingAudit;
        freight.UpdatedAt = now;

        _dbContext.FreightAuditRecords.Add(
            CreateAuditRecord(
                freight,
                previousStatus == FreightAuditStatus.Rejected
                    ? AuditActionType.Resubmitted
                    : AuditActionType.Submitted,
                previousStatus,
                FreightAuditStatus.Pending,
                null,
                publisherUserId,
                AuditOperatorType.NormalUser,
                now));

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ApproveAsync(
        long auditorUserId,
        long freightId,
        ReviewFreightRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        await EnsureFreightAuditPermissionAsync(
            auditorUserId,
            "审核通过货源",
            freightId.ToString(),
            cancellationToken);

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        var freight = await _dbContext.Freights
            .SingleOrDefaultAsync(x => x.Id == freightId, cancellationToken);

        if (freight is null)
        {
            throw new KeyNotFoundException("货源不存在。");
        }

        if (freight.AuditStatus != FreightAuditStatus.Pending)
        {
            throw new InvalidOperationException(
                "只有待审核的货源才能执行审核动作。");
        }

        var previousStatus = freight.AuditStatus;
        var now = DateTime.UtcNow;

        _dbContext.Entry(freight)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        freight.AuditStatus = FreightAuditStatus.Approved;
        freight.FreightStatus = FreightStatus.Recruiting;
        freight.LastAuditRemark = NormalizeOptional(request.AuditRemark);
        freight.LastAuditedByUserId = auditorUserId;
        freight.LastAuditedAt = now;
        freight.UpdatedAt = now;

        // 首次进入招募时写入发布时间。
        freight.PublishedAt ??= now;

        _dbContext.FreightAuditRecords.Add(
            CreateAuditRecord(
                freight,
                AuditActionType.Approved,
                previousStatus,
                FreightAuditStatus.Approved,
                NormalizeOptional(request.AuditRemark),
                auditorUserId,
                AuditOperatorType.PlatformAdmin,
                now));

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task RejectAsync(
        long auditorUserId,
        long freightId,
        ReviewFreightRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        var remark = NormalizeOptional(request.AuditRemark);

        if (string.IsNullOrWhiteSpace(remark))
        {
            throw new ArgumentException("审核拒绝必须填写审核意见。");
        }

        await EnsureFreightAuditPermissionAsync(
            auditorUserId,
            "审核拒绝货源",
            freightId.ToString(),
            cancellationToken);

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        var freight = await _dbContext.Freights
            .SingleOrDefaultAsync(x => x.Id == freightId, cancellationToken);

        if (freight is null)
        {
            throw new KeyNotFoundException("货源不存在。");
        }

        if (freight.AuditStatus != FreightAuditStatus.Pending)
        {
            throw new InvalidOperationException(
                "只有待审核的货源才能执行审核动作。");
        }

        var previousStatus = freight.AuditStatus;
        var now = DateTime.UtcNow;

        _dbContext.Entry(freight)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        freight.AuditStatus = FreightAuditStatus.Rejected;
        freight.FreightStatus = FreightStatus.Draft;
        freight.LastAuditRemark = remark;
        freight.LastAuditedByUserId = auditorUserId;
        freight.LastAuditedAt = now;
        freight.UpdatedAt = now;

        _dbContext.FreightAuditRecords.Add(
            CreateAuditRecord(
                freight,
                AuditActionType.Rejected,
                previousStatus,
                FreightAuditStatus.Rejected,
                remark,
                auditorUserId,
                AuditOperatorType.PlatformAdmin,
                now));

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<FreightAuditPageDto> GetPendingAuditsAsync(
        long auditorUserId,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (pageIndex < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }

        await EnsureFreightAuditPermissionAsync(
            auditorUserId,
            "查询待审核货源",
            null,
            cancellationToken);

        var query = _dbContext.Freights
            .AsNoTracking()
            .Where(x =>
                x.AuditStatus == FreightAuditStatus.Pending
                && x.FreightStatus == FreightStatus.PendingAudit);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.UpdatedAt)
            .ThenBy(x => x.Id)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new FreightAuditPendingItemDto
            {
                Id = x.Id,
                FreightNo = x.FreightNo,
                PublisherUserId = x.PublisherUserId,
                FreightTitle = x.FreightTitle,
                CargoName = x.CargoName,
                VisibilityType = x.VisibilityType,
                FreightStatus = x.FreightStatus,
                AuditStatus = x.AuditStatus,
                FreightVersion = x.FreightVersion,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                RowVersion = x.RowVersion
            })
            .ToListAsync(cancellationToken);

        return new FreightAuditPageDto
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    public async Task<IReadOnlyList<FreightAuditRecordDto>> GetAuditHistoryAsync(
        long publisherUserId,
        long freightId,
        CancellationToken cancellationToken = default)
    {
        var ownsFreight = await _dbContext.Freights
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == freightId && x.PublisherUserId == publisherUserId,
                cancellationToken);

        if (!ownsFreight)
        {
            return [];
        }

        return await _dbContext.FreightAuditRecords
            .AsNoTracking()
            .Where(x => x.FreightId == freightId)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Select(x => new FreightAuditRecordDto
            {
                Id = x.Id,
                AuditRecordNo = x.AuditRecordNo,
                FreightId = x.FreightId,
                FreightVersion = x.FreightVersion,
                AuditAction = x.AuditAction,
                PreviousAuditStatus = x.PreviousAuditStatus,
                CurrentAuditStatus = x.CurrentAuditStatus,
                AuditRemark = x.AuditRemark,
                OperatorUserId = x.OperatorUserId,
                OperatorType = x.OperatorType,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    private async Task EnsureFreightAuditPermissionAsync(
        long auditorUserId,
        string operationName,
        string? resourceId,
        CancellationToken cancellationToken)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            auditorUserId,
            cancellationToken);

        var authorized = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            auditorUserId,
            PlatformPermissionCodes.FreightAudit,
            cancellationToken);

        if (authorized)
        {
            return;
        }

        await _auditLogWriter.WriteAsync(
            new AuditLogEntry
            {
                ActorUserId = auditorUserId,
                ActorType = AuditOperatorType.NormalUser,
                ModuleCode = AuditLogCodes.Modules.Freight,
                ActionCode = AuditLogCodes.Actions.AccessDenied,
                ResourceType = AuditLogCodes.ResourceTypes.Freight,
                ResourceId = resourceId,
                ActionResult = AuditActionResult.Failure,
                ActionSummary = $"无权{operationName}（缺少 FREIGHT_AUDIT 权限），已拒绝。"
            },
            cancellationToken);

        throw new UnauthorizedAccessException("无权执行货源审核操作。");
    }

    private static FreightAuditRecord CreateAuditRecord(
        Freight freight,
        AuditActionType action,
        FreightAuditStatus previousStatus,
        FreightAuditStatus currentStatus,
        string? remark,
        long? operatorUserId,
        AuditOperatorType operatorType,
        DateTime now)
    {
        return new FreightAuditRecord
        {
            AuditRecordNo = GenerateAuditRecordNo(),
            FreightId = freight.Id,
            FreightVersion = freight.FreightVersion,
            AuditAction = action,
            PreviousAuditStatus = previousStatus,
            CurrentAuditStatus = currentStatus,
            AuditRemark = remark,
            OperatorUserId = operatorUserId,
            OperatorType = operatorType,
            CreatedAt = now
        };
    }

    private static string? NormalizeOptional(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }

    private static string GenerateAuditRecordNo()
    {
        return $"FAR{DateTime.UtcNow:yyyyMMddHHmmss}"
               + $"{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }
}
