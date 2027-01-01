using System.Data;
using CityRelay.Application.Drivers;
using CityRelay.Application.Drivers.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Configs;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Drivers;

/// <summary>
/// 司机资料审核服务实现（DB04）。
/// </summary>
/// <remarks>
/// 司机主表状态更新与审核历史新增必须在同一事务内完成，
/// 审核历史只新增，不允许覆盖既有记录。
/// 审核通过与拒绝、待审核分页查询要求操作人持有 DRIVER_AUDIT 权限。
/// 人工审核开关（DRIVER_PROFILE_MANUAL_AUDIT_ENABLED）未启用时（默认状态），
/// 提交资料免人工审核自动审核通过。
/// </remarks>
public sealed class DriverAuditService : IDriverAuditService
{
    /// <summary>
    /// 人工审核未启用时自动通过的固定审核意见。
    /// </summary>
    public const string AutoApproveRemark = "无需人工审核，系统自动通过";

    private readonly CityRelayDbContext _dbContext;
    private readonly AuditLogWriter _auditLogWriter;
    private readonly SystemConfigurationReader _configurationReader;

    public DriverAuditService(
        CityRelayDbContext dbContext,
        AuditLogWriter auditLogWriter,
        SystemConfigurationReader configurationReader)
    {
        _dbContext = dbContext;
        _auditLogWriter = auditLogWriter;
        _configurationReader = configurationReader;
    }

    public async Task SubmitAsync(
        long userId,
        long driverId,
        SubmitDriverAuditRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var driver = await _dbContext.Drivers
            .SingleOrDefaultAsync(
                x => x.Id == driverId && x.UserId == userId,
                cancellationToken);

        if (driver is null)
        {
            throw new KeyNotFoundException("司机档案不存在或无权操作。");
        }

        if (driver.DriverStatus == DriverStatus.Cancelled)
        {
            throw new InvalidOperationException("已注销司机档案不能提交审核。");
        }

        var previousStatus = driver.AuditStatus;

        if (previousStatus is not (
            DriverAuditStatus.NotSubmitted or
            DriverAuditStatus.Rejected))
        {
            throw new InvalidOperationException(
                "司机当前审核状态不允许提交审核。");
        }

        // 将客户端读取到的版本作为并发检查基准。
        _dbContext.Entry(driver)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        var now = DateTime.UtcNow;
        var manualAuditEnabled =
            await _configurationReader.IsDriverProfileManualAuditEnabledAsync(
                cancellationToken);

        if (!manualAuditEnabled)
        {
            // 人工审核未启用（默认状态）：提交即自动审核通过，
            // 不经过待审核态，主表更新与审核历史在同一事务内完成。
            driver.AuditStatus = DriverAuditStatus.Approved;
            driver.LastAuditRemark = AutoApproveRemark;
            driver.LastAuditedByUserId = null;
            driver.LastAuditedAt = now;
            driver.UpdatedAt = now;

            var autoRecord = new DriverAuditRecord
            {
                AuditRecordNo = GenerateNo("DAR"),
                DriverId = driver.Id,
                AuditAction = AuditActionType.Approved,
                PreviousAuditStatus = previousStatus,
                CurrentAuditStatus = DriverAuditStatus.Approved,
                AuditRemark = AutoApproveRemark,
                OperatorUserId = userId,
                OperatorType = AuditOperatorType.NormalUser,
                CreatedAt = now
            };

            _dbContext.DriverAuditRecords.Add(autoRecord);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        driver.AuditStatus = DriverAuditStatus.Pending;
        driver.LastAuditRemark = null;
        driver.LastAuditedByUserId = null;
        driver.LastAuditedAt = null;
        driver.UpdatedAt = now;

        var record = new DriverAuditRecord
        {
            AuditRecordNo = GenerateNo("DAR"),
            DriverId = driver.Id,
            AuditAction = previousStatus == DriverAuditStatus.Rejected
                ? AuditActionType.Resubmitted
                : AuditActionType.Submitted,
            PreviousAuditStatus = previousStatus,
            CurrentAuditStatus = DriverAuditStatus.Pending,
            OperatorUserId = userId,
            OperatorType = AuditOperatorType.NormalUser,
            CreatedAt = now
        };

        _dbContext.DriverAuditRecords.Add(record);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ApproveAsync(
        long auditorUserId,
        long driverId,
        ReviewDriverRequest request,
        CancellationToken cancellationToken = default)
    {
        await ReviewAsync(
            auditorUserId,
            driverId,
            request,
            DriverAuditStatus.Approved,
            AuditActionType.Approved,
            cancellationToken);
    }

    public async Task RejectAsync(
        long auditorUserId,
        long driverId,
        ReviewDriverRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.AuditRemark))
        {
            throw new ArgumentException("审核拒绝必须填写审核意见。");
        }

        await ReviewAsync(
            auditorUserId,
            driverId,
            request,
            DriverAuditStatus.Rejected,
            AuditActionType.Rejected,
            cancellationToken);
    }

    public async Task<PendingDriverAuditPageDto> GetPendingPageAsync(
        long auditorUserId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageNumber));
        }

        if (pageSize < 1 || pageSize > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                "每页数量必须在 1 到 100 之间。");
        }

        await EnsureDriverAuditPermissionAsync(
            auditorUserId,
            "查询待审核司机",
            null,
            cancellationToken);

        var query = _dbContext.Drivers
            .AsNoTracking()
            .Where(x =>
                x.AuditStatus == DriverAuditStatus.Pending
                && x.DriverStatus != DriverStatus.Cancelled);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.UpdatedAt)
            .ThenBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new DriverDto
            {
                Id = x.Id,
                DriverNo = x.DriverNo,
                UserId = x.UserId,
                DriverName = x.DriverName,
                DriverStatus = x.DriverStatus,
                AuditStatus = x.AuditStatus,
                LastAuditRemark = x.LastAuditRemark,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                RowVersion = x.RowVersion
            })
            .ToListAsync(cancellationToken);

        return new PendingDriverAuditPageDto
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<DriverAuditHistoryDto?> GetHistoryAsync(
        long userId,
        long driverId,
        CancellationToken cancellationToken = default)
    {
        var ownsDriver = await _dbContext.Drivers
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == driverId && x.UserId == userId,
                cancellationToken);

        if (!ownsDriver)
        {
            return null;
        }

        var records = await _dbContext.DriverAuditRecords
            .AsNoTracking()
            .Where(x => x.DriverId == driverId)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Select(x => new DriverAuditRecordDto
            {
                Id = x.Id,
                AuditRecordNo = x.AuditRecordNo,
                DriverId = x.DriverId,
                AuditAction = x.AuditAction,
                PreviousAuditStatus = x.PreviousAuditStatus,
                CurrentAuditStatus = x.CurrentAuditStatus,
                AuditRemark = x.AuditRemark,
                OperatorUserId = x.OperatorUserId,
                OperatorType = x.OperatorType,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new DriverAuditHistoryDto
        {
            DriverId = driverId,
            Items = records
        };
    }

    public async Task<DriverAuditToggleStateDto> GetToggleStateAsync(
        long auditorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureDriverAuditPermissionAsync(
            auditorUserId,
            "查询司机审核开关状态",
            null,
            cancellationToken);

        var manualAuditEnabled =
            await _configurationReader.IsDriverProfileManualAuditEnabledAsync(
                cancellationToken);

        return new DriverAuditToggleStateDto
        {
            ManualAuditEnabled = manualAuditEnabled
        };
    }

    public async Task<AutoApprovePendingResultDto> AutoApprovePendingAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureDriverAuditPermissionAsync(
            operatorUserId,
            "一键自动通过待审核司机",
            null,
            cancellationToken);

        var manualAuditEnabled =
            await _configurationReader.IsDriverProfileManualAuditEnabledAsync(
                cancellationToken);

        if (manualAuditEnabled)
        {
            throw new InvalidOperationException(
                "人工审核开关开启时不能批量自动通过。");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var pendingDrivers = await _dbContext.Drivers
            .Where(x =>
                x.AuditStatus == DriverAuditStatus.Pending
                && x.DriverStatus != DriverStatus.Cancelled)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        foreach (var driver in pendingDrivers)
        {
            driver.AuditStatus = DriverAuditStatus.Approved;
            driver.LastAuditRemark = AutoApproveRemark;
            driver.LastAuditedByUserId = null;
            driver.LastAuditedAt = now;
            driver.UpdatedAt = now;

            _dbContext.DriverAuditRecords.Add(new DriverAuditRecord
            {
                AuditRecordNo = GenerateNo("DAR"),
                DriverId = driver.Id,
                AuditAction = AuditActionType.Approved,
                PreviousAuditStatus = DriverAuditStatus.Pending,
                CurrentAuditStatus = DriverAuditStatus.Approved,
                AuditRemark = AutoApproveRemark,
                OperatorUserId = operatorUserId,
                OperatorType = AuditOperatorType.PlatformAdmin,
                CreatedAt = now
            });
        }

        _auditLogWriter.Add(new AuditLogEntry
        {
            ActorUserId = operatorUserId,
            ActorType = AuditOperatorType.PlatformAdmin,
            ModuleCode = AuditLogCodes.Modules.Driver,
            ActionCode = AuditLogCodes.Actions.DriverAuditAutoApprove,
            ResourceType = AuditLogCodes.ResourceTypes.Driver,
            ResourceId = null,
            ActionResult = AuditActionResult.Success,
            ActionSummary = $"人工审核未启用，一键自动通过 {pendingDrivers.Count} 条待审核司机档案。"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AutoApprovePendingResultDto
        {
            ApprovedCount = pendingDrivers.Count
        };
    }

    private async Task ReviewAsync(
        long auditorUserId,
        long driverId,
        ReviewDriverRequest request,
        DriverAuditStatus targetStatus,
        AuditActionType action,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        await EnsureDriverAuditPermissionAsync(
            auditorUserId,
            action == AuditActionType.Approved ? "审核通过司机资料" : "审核拒绝司机资料",
            driverId.ToString(),
            cancellationToken);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var auditor = await _dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == auditorUserId,
                cancellationToken);

        if (auditor is null)
        {
            throw new KeyNotFoundException("审核人不存在。");
        }

        if (auditor.UserStatus != UserStatus.Normal)
        {
            throw new InvalidOperationException("审核人账户不可用。");
        }

        var driver = await _dbContext.Drivers
            .SingleOrDefaultAsync(
                x => x.Id == driverId,
                cancellationToken);

        if (driver is null)
        {
            throw new KeyNotFoundException("司机档案不存在。");
        }

        if (driver.DriverStatus == DriverStatus.Cancelled)
        {
            throw new InvalidOperationException("已注销司机档案不能审核。");
        }

        if (driver.AuditStatus != DriverAuditStatus.Pending)
        {
            throw new InvalidOperationException(
                "司机当前不在待审核状态，不能执行审核。");
        }

        // 将客户端读取到的版本作为并发检查基准。
        _dbContext.Entry(driver)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        var now = DateTime.UtcNow;
        var previousStatus = driver.AuditStatus;

        driver.AuditStatus = targetStatus;
        driver.LastAuditRemark = string.IsNullOrWhiteSpace(request.AuditRemark)
            ? null
            : request.AuditRemark.Trim();
        driver.LastAuditedByUserId = auditorUserId;
        driver.LastAuditedAt = now;
        driver.UpdatedAt = now;

        var record = new DriverAuditRecord
        {
            AuditRecordNo = GenerateNo("DAR"),
            DriverId = driver.Id,
            AuditAction = action,
            PreviousAuditStatus = previousStatus,
            CurrentAuditStatus = targetStatus,
            AuditRemark = driver.LastAuditRemark,
            OperatorUserId = auditorUserId,
            OperatorType = AuditOperatorType.PlatformAdmin,
            CreatedAt = now
        };

        _dbContext.DriverAuditRecords.Add(record);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task EnsureDriverAuditPermissionAsync(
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
            PlatformPermissionCodes.DriverAudit,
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
                ModuleCode = AuditLogCodes.Modules.Driver,
                ActionCode = AuditLogCodes.Actions.AccessDenied,
                ResourceType = AuditLogCodes.ResourceTypes.Driver,
                ResourceId = resourceId,
                ActionResult = AuditActionResult.Failure,
                ActionSummary = $"无权{operationName}（缺少 DRIVER_AUDIT 权限），已拒绝。"
            },
            cancellationToken);

        throw new UnauthorizedAccessException("无权执行司机审核操作。");
    }

    private static string GenerateNo(string prefix)
    {
        return $"{prefix}{DateTime.UtcNow:yyyyMMddHHmmss}{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }
}
