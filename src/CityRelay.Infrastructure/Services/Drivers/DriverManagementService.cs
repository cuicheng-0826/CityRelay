using CityRelay.Application.Drivers;
using CityRelay.Application.Drivers.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Audits;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Drivers;

/// <summary>
/// 司机档案管理服务实现（DB04）。
/// </summary>
public sealed class DriverManagementService : IDriverManagementService
{
    private const int MaxDriverNameLength = 50;

    private readonly CityRelayDbContext _dbContext;
    private readonly AuditLogWriter _auditLogWriter;

    public DriverManagementService(
        CityRelayDbContext dbContext,
        AuditLogWriter auditLogWriter)
    {
        _dbContext = dbContext;
        _auditLogWriter = auditLogWriter;
    }

    public async Task<long> CreateAsync(
        long userId,
        CreateDriverRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var driverName = ValidateDriverName(request.DriverName);

        var user = await _dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null)
        {
            throw new KeyNotFoundException("用户不存在。");
        }

        if (user.UserStatus != UserStatus.Normal)
        {
            throw new InvalidOperationException(
                "当前账号不可用，不能建立司机档案。");
        }

        var hasActiveDriver = await _dbContext.Drivers
            .AnyAsync(
                x => x.UserId == userId
                     && x.DriverStatus != DriverStatus.Cancelled,
                cancellationToken);

        if (hasActiveDriver)
        {
            throw new InvalidOperationException(
                "该用户已存在司机主资料，不能重复建立。");
        }

        var now = DateTime.UtcNow;

        var driver = new Driver
        {
            DriverNo = GenerateDriverNo(),
            UserId = userId,
            DriverName = driverName,
            DriverStatus = DriverStatus.Normal,
            AuditStatus = DriverAuditStatus.NotSubmitted,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Drivers.Add(driver);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // UQ_Drivers_UserId 唯一约束兜底并发建立。
            throw new InvalidOperationException(
                "该用户已存在司机主资料，不能重复建立。");
        }

        return driver.Id;
    }

    public async Task<DriverDto?> GetByIdAsync(
        long userId,
        long driverId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.Id == driverId && x.UserId == userId)
            .Select(x => new DriverDto
            {
                Id = x.Id,
                DriverNo = x.DriverNo,
                UserId = x.UserId,
                DriverName = x.DriverName,
                DriverStatus = x.DriverStatus,
                AuditStatus = x.AuditStatus,
                LastAuditRemark = x.LastAuditRemark,
                LastAuditedByUserId = x.LastAuditedByUserId,
                LastAuditedAt = x.LastAuditedAt,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                RowVersion = x.RowVersion
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<DriverDto?> GetByUserIdAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        // 当前档案取最新一份：注销后未重建时为已注销档案，重建后为新档案。
        return await _dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.Id)
            .Select(x => new DriverDto
            {
                Id = x.Id,
                DriverNo = x.DriverNo,
                UserId = x.UserId,
                DriverName = x.DriverName,
                DriverStatus = x.DriverStatus,
                AuditStatus = x.AuditStatus,
                LastAuditRemark = x.LastAuditRemark,
                LastAuditedByUserId = x.LastAuditedByUserId,
                LastAuditedAt = x.LastAuditedAt,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                RowVersion = x.RowVersion
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<DriverDto>> GetListByUserIdAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        // 返回本人全部档案（含已注销历史档案），最新在前，供证件页选择所属司机。
        return await _dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.Id)
            .Select(x => new DriverDto
            {
                Id = x.Id,
                DriverNo = x.DriverNo,
                UserId = x.UserId,
                DriverName = x.DriverName,
                DriverStatus = x.DriverStatus,
                AuditStatus = x.AuditStatus,
                LastAuditRemark = x.LastAuditRemark,
                LastAuditedByUserId = x.LastAuditedByUserId,
                LastAuditedAt = x.LastAuditedAt,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                RowVersion = x.RowVersion
            })
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        long userId,
        long driverId,
        UpdateDriverRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var driverName = ValidateDriverName(request.DriverName);

        if (request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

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
            throw new InvalidOperationException("已注销司机档案不能修改。");
        }

        // 将客户端读取到的版本作为并发检查基准。
        _dbContext.Entry(driver)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        driver.DriverName = driverName;

        // 资料发生变更，需要重新提交审核。
        driver.AuditStatus = DriverAuditStatus.NotSubmitted;
        driver.LastAuditRemark = null;
        driver.LastAuditedByUserId = null;
        driver.LastAuditedAt = null;
        driver.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangeStatusAsync(
        long userId,
        long driverId,
        DriverStatus targetStatus,
        byte[] rowVersion,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(targetStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(targetStatus));
        }

        if (rowVersion is null || rowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        var driver = await _dbContext.Drivers
            .SingleOrDefaultAsync(
                x => x.Id == driverId && x.UserId == userId,
                cancellationToken);

        if (driver is null)
        {
            throw new KeyNotFoundException("司机档案不存在或无权操作。");
        }

        var currentStatus = driver.DriverStatus;

        if (currentStatus == DriverStatus.Cancelled)
        {
            throw new InvalidOperationException(
                "已注销司机档案不能再次变更状态。");
        }

        if (currentStatus == targetStatus)
        {
            return;
        }

        // 用户侧自助入口只允许注销。禁用与恢复正常属于平台侧动作，
        // 由 ChangeStatusByPlatformAsync 提供给持有 DRIVER_AUDIT 权限的后台人员。
        if (targetStatus == DriverStatus.Disabled)
        {
            throw new InvalidOperationException(
                "禁用司机档案属于平台侧操作，当前不开放自助入口。");
        }

        if (targetStatus == DriverStatus.Normal)
        {
            throw new InvalidOperationException(
                "恢复司机档案正常状态属于平台侧操作，当前不开放自助入口。");
        }

        if (targetStatus == DriverStatus.Cancelled)
        {
            var now = DateTime.UtcNow;

            var hasUnfinishedAuthorization =
                await _dbContext.DriverVehicles.AnyAsync(
                    x =>
                        x.DriverId == driverId &&
                        x.AuthorizationStatus ==
                            DriverVehicleAuthorizationStatus.Active &&
                        (!x.EndAt.HasValue || x.EndAt > now),
                    cancellationToken);

            if (hasUnfinishedAuthorization)
            {
                throw new InvalidOperationException(
                    "该司机存在尚未结束的车辆授权，不能注销。");
            }
        }

        _dbContext.Entry(driver)
            .Property(x => x.RowVersion)
            .OriginalValue = rowVersion;

        driver.DriverStatus = targetStatus;
        driver.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangeStatusByPlatformAsync(
        long operatorUserId,
        long driverId,
        DriverStatus targetStatus,
        byte[] rowVersion,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(targetStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(targetStatus));
        }

        if (targetStatus is not (DriverStatus.Disabled or DriverStatus.Normal))
        {
            throw new ArgumentException(
                "平台侧只支持禁用或恢复正常司机档案。");
        }

        if (rowVersion is null || rowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            operatorUserId,
            cancellationToken);

        var authorized = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            operatorUserId,
            PlatformPermissionCodes.DriverAudit,
            cancellationToken);

        if (!authorized)
        {
            await _auditLogWriter.WriteAsync(
                new AuditLogEntry
                {
                    ActorUserId = operatorUserId,
                    ActorType = AuditOperatorType.NormalUser,
                    ModuleCode = AuditLogCodes.Modules.Driver,
                    ActionCode = AuditLogCodes.Actions.AccessDenied,
                    ResourceType = AuditLogCodes.ResourceTypes.Driver,
                    ResourceId = driverId.ToString(),
                    ActionResult = AuditActionResult.Failure,
                    ActionSummary = "无权变更司机业务状态（缺少 DRIVER_AUDIT 权限），已拒绝。"
                },
                cancellationToken);

            throw new UnauthorizedAccessException("无权执行司机状态变更操作。");
        }

        var driver = await _dbContext.Drivers
            .SingleOrDefaultAsync(x => x.Id == driverId, cancellationToken);

        if (driver is null)
        {
            throw new KeyNotFoundException("司机档案不存在。");
        }

        var currentStatus = driver.DriverStatus;

        if (currentStatus == DriverStatus.Cancelled)
        {
            throw new InvalidOperationException(
                "已注销司机档案不能再次变更状态。");
        }

        if (currentStatus == targetStatus)
        {
            return;
        }

        _dbContext.Entry(driver)
            .Property(x => x.RowVersion)
            .OriginalValue = rowVersion;

        var now = DateTime.UtcNow;

        driver.DriverStatus = targetStatus;
        driver.UpdatedAt = now;

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Driver,
                ActionCode = AuditLogCodes.Actions.DriverStatusChange,
                ResourceType = AuditLogCodes.ResourceTypes.Driver,
                ResourceId = driver.DriverNo,
                ActionResult = AuditActionResult.Success,
                ActionSummary = targetStatus == DriverStatus.Disabled
                    ? $"平台禁用司机档案 {driver.DriverNo}。"
                    : $"平台恢复司机档案 {driver.DriverNo} 为正常状态。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string ValidateDriverName(string driverName)
    {
        if (string.IsNullOrWhiteSpace(driverName))
        {
            throw new ArgumentException("司机姓名不能为空。");
        }

        var trimmed = driverName.Trim();

        if (trimmed.Length > MaxDriverNameLength)
        {
            throw new ArgumentException(
                $"司机姓名长度不能超过 {MaxDriverNameLength} 个字符。");
        }

        return trimmed;
    }

    private static string GenerateDriverNo()
    {
        return $"D{DateTime.UtcNow:yyyyMMddHHmmss}"
               + $"{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }
}
