using System.Data;
using CityRelay.Application.Vehicles;
using CityRelay.Application.Vehicles.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Configs;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Vehicles;

/// <summary>
/// 车辆资料审核服务实现（DB05）。
/// </summary>
/// <remarks>
/// 车辆主表状态更新与审核历史新增必须在同一事务内完成，
/// 审核历史只新增，不允许覆盖既有记录。
/// 审核通过与拒绝、待审核分页查询要求操作人持有 VEHICLE_AUDIT 权限。
/// 人工审核开关（VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED）未启用时（默认状态），
/// 提交资料免人工审核自动审核通过。
/// </remarks>
public sealed class VehicleAuditService : IVehicleAuditService
{
    /// <summary>
    /// 人工审核未启用时自动通过的固定审核意见。
    /// </summary>
    public const string AutoApproveRemark = "无需人工审核，系统自动通过";

    private readonly CityRelayDbContext _dbContext;
    private readonly AuditLogWriter _auditLogWriter;
    private readonly SystemConfigurationReader _configurationReader;

    public VehicleAuditService(
        CityRelayDbContext dbContext,
        AuditLogWriter auditLogWriter,
        SystemConfigurationReader configurationReader)
    {
        _dbContext = dbContext;
        _auditLogWriter = auditLogWriter;
        _configurationReader = configurationReader;
    }

    public async Task SubmitAsync(
        long ownerUserId,
        long vehicleId,
        SubmitVehicleAuditRequest request,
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

        var vehicle = await _dbContext.Vehicles
            .SingleOrDefaultAsync(
                x => x.Id == vehicleId && x.OwnerUserId == ownerUserId,
                cancellationToken);

        if (vehicle is null)
        {
            throw new KeyNotFoundException("车辆不存在或无权操作。");
        }

        if (vehicle.VehicleStatus == VehicleStatus.Cancelled)
        {
            throw new InvalidOperationException("已注销车辆不能提交审核。");
        }

        var previousStatus = vehicle.AuditStatus;

        if (previousStatus is not (
            VehicleAuditStatus.NotSubmitted or
            VehicleAuditStatus.Rejected))
        {
            throw new InvalidOperationException(
                "车辆当前审核状态不允许提交审核。");
        }

        // 将客户端读取到的版本作为并发检查基准。
        _dbContext.Entry(vehicle)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        var now = DateTime.UtcNow;
        var manualAuditEnabled =
            await _configurationReader.IsVehicleProfileManualAuditEnabledAsync(
                cancellationToken);

        if (!manualAuditEnabled)
        {
            // 人工审核未启用（默认状态）：提交即自动审核通过，
            // 不经过待审核态，主表更新与审核历史在同一事务内完成。
            vehicle.AuditStatus = VehicleAuditStatus.Approved;
            vehicle.LastAuditRemark = AutoApproveRemark;
            vehicle.LastAuditedByUserId = null;
            vehicle.LastAuditedAt = now;
            vehicle.UpdatedAt = now;

            var autoRecord = new VehicleAuditRecord
            {
                AuditRecordNo = GenerateNo("VAR"),
                VehicleId = vehicle.Id,
                AuditAction = AuditActionType.Approved,
                PreviousAuditStatus = (byte)previousStatus,
                CurrentAuditStatus = (byte)VehicleAuditStatus.Approved,
                AuditRemark = AutoApproveRemark,
                OperatorUserId = ownerUserId,
                OperatorType = AuditOperatorType.NormalUser,
                CreatedAt = now
            };

            _dbContext.VehicleAuditRecords.Add(autoRecord);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        vehicle.AuditStatus = VehicleAuditStatus.Pending;
        vehicle.LastAuditRemark = null;
        vehicle.LastAuditedByUserId = null;
        vehicle.LastAuditedAt = null;
        vehicle.UpdatedAt = now;

        var record = new VehicleAuditRecord
        {
            AuditRecordNo = GenerateNo("VAR"),
            VehicleId = vehicle.Id,
            AuditAction = previousStatus == VehicleAuditStatus.Rejected
                ? AuditActionType.Resubmitted
                : AuditActionType.Submitted,
            PreviousAuditStatus = (byte)previousStatus,
            CurrentAuditStatus = (byte)VehicleAuditStatus.Pending,
            OperatorUserId = ownerUserId,
            OperatorType = AuditOperatorType.NormalUser,
            CreatedAt = now
        };

        _dbContext.VehicleAuditRecords.Add(record);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ApproveAsync(
        long auditorUserId,
        long vehicleId,
        ReviewVehicleRequest request,
        CancellationToken cancellationToken = default)
    {
        await ReviewAsync(
            auditorUserId,
            vehicleId,
            request,
            VehicleAuditStatus.Approved,
            AuditActionType.Approved,
            cancellationToken);
    }

    public async Task RejectAsync(
        long auditorUserId,
        long vehicleId,
        ReviewVehicleRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.AuditRemark))
        {
            throw new ArgumentException("审核拒绝必须填写审核意见。");
        }

        await ReviewAsync(
            auditorUserId,
            vehicleId,
            request,
            VehicleAuditStatus.Rejected,
            AuditActionType.Rejected,
            cancellationToken);
    }

    public async Task<PendingVehicleAuditPageDto> GetPendingPageAsync(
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

        await EnsureVehicleAuditPermissionAsync(
            auditorUserId,
            "查询待审核车辆",
            null,
            cancellationToken);

        var query = _dbContext.Vehicles
            .AsNoTracking()
            .Where(x => x.AuditStatus == VehicleAuditStatus.Pending);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.UpdatedAt)
            .ThenBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new VehicleDto
            {
                Id = x.Id,
                VehicleNo = x.VehicleNo,
                OwnerUserId = x.OwnerUserId,
                PlateNumber = x.PlateNumber,
                VehicleType = x.VehicleType,
                VehicleLength = x.VehicleLength,
                LoadWeight = x.LoadWeight,
                VehicleStatus = x.VehicleStatus,
                AuditStatus = x.AuditStatus,
                LastAuditRemark = x.LastAuditRemark,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                RowVersion = x.RowVersion
            })
            .ToListAsync(cancellationToken);

        return new PendingVehicleAuditPageDto
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<VehicleAuditHistoryDto?> GetHistoryAsync(
        long ownerUserId,
        long vehicleId,
        CancellationToken cancellationToken = default)
    {
        var ownsVehicle = await _dbContext.Vehicles
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == vehicleId && x.OwnerUserId == ownerUserId,
                cancellationToken);

        if (!ownsVehicle)
        {
            return null;
        }

        var records = await _dbContext.VehicleAuditRecords
            .AsNoTracking()
            .Where(x => x.VehicleId == vehicleId)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Select(x => new VehicleAuditRecordDto
            {
                Id = x.Id,
                AuditRecordNo = x.AuditRecordNo,
                VehicleId = x.VehicleId,
                AuditAction = x.AuditAction,
                PreviousAuditStatus = x.PreviousAuditStatus.HasValue
                    ? (VehicleAuditStatus?)x.PreviousAuditStatus.Value
                    : null,
                CurrentAuditStatus = (VehicleAuditStatus)x.CurrentAuditStatus,
                AuditRemark = x.AuditRemark,
                OperatorUserId = x.OperatorUserId,
                OperatorType = x.OperatorType,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new VehicleAuditHistoryDto
        {
            VehicleId = vehicleId,
            Items = records
        };
    }

    public async Task<VehicleAuditToggleStateDto> GetToggleStateAsync(
        long auditorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureVehicleAuditPermissionAsync(
            auditorUserId,
            "查询车辆审核开关状态",
            null,
            cancellationToken);

        var manualAuditEnabled =
            await _configurationReader.IsVehicleProfileManualAuditEnabledAsync(
                cancellationToken);

        return new VehicleAuditToggleStateDto
        {
            ManualAuditEnabled = manualAuditEnabled
        };
    }

    public async Task<AutoApprovePendingVehiclesResultDto> AutoApprovePendingAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureVehicleAuditPermissionAsync(
            operatorUserId,
            "一键自动通过待审核车辆",
            null,
            cancellationToken);

        var manualAuditEnabled =
            await _configurationReader.IsVehicleProfileManualAuditEnabledAsync(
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

        var pendingVehicles = await _dbContext.Vehicles
            .Where(x =>
                x.AuditStatus == VehicleAuditStatus.Pending
                && x.VehicleStatus != VehicleStatus.Cancelled)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        foreach (var vehicle in pendingVehicles)
        {
            vehicle.AuditStatus = VehicleAuditStatus.Approved;
            vehicle.LastAuditRemark = AutoApproveRemark;
            vehicle.LastAuditedByUserId = null;
            vehicle.LastAuditedAt = now;
            vehicle.UpdatedAt = now;

            _dbContext.VehicleAuditRecords.Add(new VehicleAuditRecord
            {
                AuditRecordNo = GenerateNo("VAR"),
                VehicleId = vehicle.Id,
                AuditAction = AuditActionType.Approved,
                PreviousAuditStatus = (byte)VehicleAuditStatus.Pending,
                CurrentAuditStatus = (byte)VehicleAuditStatus.Approved,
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
            ModuleCode = AuditLogCodes.Modules.Vehicle,
            ActionCode = AuditLogCodes.Actions.VehicleAuditAutoApprove,
            ResourceType = AuditLogCodes.ResourceTypes.Vehicle,
            ResourceId = null,
            ActionResult = AuditActionResult.Success,
            ActionSummary = $"人工审核未启用，一键自动通过 {pendingVehicles.Count} 条待审核车辆。"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AutoApprovePendingVehiclesResultDto
        {
            ApprovedCount = pendingVehicles.Count
        };
    }

    private async Task ReviewAsync(
        long auditorUserId,
        long vehicleId,
        ReviewVehicleRequest request,
        VehicleAuditStatus targetStatus,
        AuditActionType action,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        await EnsureVehicleAuditPermissionAsync(
            auditorUserId,
            action == AuditActionType.Approved ? "审核通过车辆" : "审核拒绝车辆",
            vehicleId.ToString(),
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

        var vehicle = await _dbContext.Vehicles
            .SingleOrDefaultAsync(
                x => x.Id == vehicleId,
                cancellationToken);

        if (vehicle is null)
        {
            throw new KeyNotFoundException("车辆不存在。");
        }

        if (vehicle.AuditStatus != VehicleAuditStatus.Pending)
        {
            throw new InvalidOperationException(
                "车辆当前不在待审核状态，不能执行审核。");
        }

        // 将客户端读取到的版本作为并发检查基准。
        _dbContext.Entry(vehicle)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        var now = DateTime.UtcNow;
        var previousStatus = vehicle.AuditStatus;

        vehicle.AuditStatus = targetStatus;
        vehicle.LastAuditRemark = string.IsNullOrWhiteSpace(request.AuditRemark)
            ? null
            : request.AuditRemark.Trim();
        vehicle.LastAuditedByUserId = auditorUserId;
        vehicle.LastAuditedAt = now;
        vehicle.UpdatedAt = now;

        var record = new VehicleAuditRecord
        {
            AuditRecordNo = GenerateNo("VAR"),
            VehicleId = vehicle.Id,
            AuditAction = action,
            PreviousAuditStatus = (byte)previousStatus,
            CurrentAuditStatus = (byte)targetStatus,
            AuditRemark = vehicle.LastAuditRemark,
            OperatorUserId = auditorUserId,
            OperatorType = AuditOperatorType.PlatformAdmin,
            CreatedAt = now
        };

        _dbContext.VehicleAuditRecords.Add(record);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task EnsureVehicleAuditPermissionAsync(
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
            PlatformPermissionCodes.VehicleAudit,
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
                ModuleCode = AuditLogCodes.Modules.Vehicle,
                ActionCode = AuditLogCodes.Actions.AccessDenied,
                ResourceType = AuditLogCodes.ResourceTypes.Vehicle,
                ResourceId = resourceId,
                ActionResult = AuditActionResult.Failure,
                ActionSummary = $"无权{operationName}（缺少 VEHICLE_AUDIT 权限），已拒绝。"
            },
            cancellationToken);

        throw new UnauthorizedAccessException("无权执行车辆审核操作。");
    }

    private static string GenerateNo(string prefix)
    {
        return $"{prefix}{DateTime.UtcNow:yyyyMMddHHmmss}{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }
}
