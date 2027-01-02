using System.Data;
using System.Text;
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
/// 司机证件管理服务实现（DB04）。
/// 证件审核要求操作人持有 DRIVER_AUDIT 权限。
/// 人工审核开关（DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED）未启用时（默认状态），
/// 提交审核免人工审核自动审核通过。
/// </summary>
public sealed class DriverCertificateService : IDriverCertificateService
{
    /// <summary>
    /// 密文列 varbinary(512)，其中 nonce 占 12 字节、tag 占 16 字节，
    /// 因此明文 UTF-8 字节数上限为 484。
    /// </summary>
    private const int MaxPlaintextBytes = 484;

    /// <summary>
    /// 换发自动作废待审核老版本时写入的固定审核意见。
    /// </summary>
    public const string AutoVoidAuditRemark = "提交新版本，老版本自动作废";

    /// <summary>
    /// 人工审核未启用时自动通过的固定审核意见。
    /// </summary>
    public const string AutoApproveAuditRemark = "无需人工审核，系统自动通过";

    private readonly CityRelayDbContext _dbContext;
    private readonly SecurityCryptoService _cryptoService;
    private readonly AuditLogWriter _auditLogWriter;
    private readonly SystemConfigurationReader _configurationReader;

    public DriverCertificateService(
        CityRelayDbContext dbContext,
        SecurityCryptoService cryptoService,
        AuditLogWriter auditLogWriter,
        SystemConfigurationReader configurationReader)
    {
        _dbContext = dbContext;
        _cryptoService = cryptoService;
        _auditLogWriter = auditLogWriter;
        _configurationReader = configurationReader;
    }

    public async Task<long> CreateAsync(
        long userId,
        long driverId,
        CreateDriverCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (driverId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(driverId));
        }

        ValidateRequest(request);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // 1. 校验用户状态。
        var isActiveUser = await _dbContext.Users
            .AnyAsync(
                x => x.Id == userId && x.UserStatus == UserStatus.Normal,
                cancellationToken);

        if (!isActiveUser)
        {
            throw new InvalidOperationException(
                "用户不存在或当前账号不可用。");
        }

        // 2. 校验司机归属及状态。
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == driverId && x.UserId == userId,
                cancellationToken);

        if (driver is null)
        {
            throw new KeyNotFoundException("司机档案不存在或无权操作。");
        }

        if (driver.DriverStatus == DriverStatus.Cancelled)
        {
            throw new InvalidOperationException(
                "已注销司机档案不能新增证件。");
        }

        // 3. 校验附件。
        await EnsureFilesOwnedAsync(
            userId,
            request.FrontFileId,
            request.BackFileId,
            cancellationToken);

        // 4. 同一司机、同一证件类型只允许一个当前版本。
        var hasCurrentCertificate =
            await _dbContext.DriverCertificates
                .AnyAsync(
                    x =>
                        x.DriverId == driverId &&
                        x.CertificateType == request.CertificateType &&
                        x.IsCurrent,
                    cancellationToken);

        if (hasCurrentCertificate)
        {
            throw new InvalidOperationException(
                "该证件类型已存在当前版本，请使用证件换发功能。");
        }

        // 5. 证件号码加密及 HMAC。
        var (ciphertext, certificateNumberHash) =
            EncryptCertificateNumber(request.CertificateNumber);

        // 6. 创建证件记录。
        var now = DateTime.UtcNow;

        var certificate = new DriverCertificate
        {
            CertificateNo = Guid.NewGuid().ToString("N"),
            DriverId = driverId,
            CertificateType = request.CertificateType,
            CertificateNumberCiphertext = ciphertext,
            CertificateNumberHash = certificateNumberHash,
            FrontFileId = request.FrontFileId,
            BackFileId = request.BackFileId,
            IssueDate = request.IssueDate,
            ExpiryDate = request.ExpiryDate,
            IsCurrent = true,
            CertificateStatus = DriverCertificateStatus.NotSubmitted,
            AuditedByUserId = null,
            AuditedAt = null,
            AuditRemark = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.DriverCertificates.Add(certificate);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return certificate.Id;
    }

    public async Task UpdateAsync(
        long userId,
        long certificateId,
        UpdateDriverCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (certificateId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(certificateId));
        }

        // SQL Server rowversion 固定为 8 字节。
        if (request.RowVersion is null || request.RowVersion.Length != 8)
        {
            throw new ArgumentException(
                "证件版本信息无效。",
                nameof(request.RowVersion));
        }

        ValidateUpdateRequest(request);

        var user = await _dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null)
        {
            throw new KeyNotFoundException("用户不存在。");
        }

        if (user.UserStatus != UserStatus.Normal)
        {
            throw new InvalidOperationException("当前用户状态不可操作司机证件。");
        }

        var certificate = await _dbContext.DriverCertificates
            .Include(x => x.Driver)
            .FirstOrDefaultAsync(
                x => x.Id == certificateId,
                cancellationToken);

        if (certificate is null || certificate.Driver.UserId != userId)
        {
            throw new KeyNotFoundException("司机证件不存在或无权操作。");
        }

        if (!certificate.IsCurrent)
        {
            throw new InvalidOperationException("历史版本证件不允许修改。");
        }

        if (certificate.Driver.DriverStatus == DriverStatus.Cancelled)
        {
            throw new InvalidOperationException(
                "已注销司机档案不允许修改证件。");
        }

        // 只允许修改未提交或审核拒绝的证件。
        var currentStatus = certificate.CertificateStatus;

        if (currentStatus is not DriverCertificateStatus.NotSubmitted
            and not DriverCertificateStatus.Rejected)
        {
            throw new InvalidOperationException(
                "当前证件状态不允许修改，请通过换发生成新版本。");
        }

        // 在修改任何字段之前，先检查客户端提交的 RowVersion。
        if (!certificate.RowVersion.SequenceEqual(request.RowVersion))
        {
            throw new DbUpdateConcurrencyException(
                "司机证件已被其他操作修改，请刷新后重试。");
        }

        // 附件校验。
        await EnsureFilesOwnedAsync(
            userId,
            request.FrontFileId,
            request.BackFileId,
            cancellationToken);

        // 更新证件号码：null 表示清空证件号码。
        if (request.CertificateNumber is null)
        {
            certificate.CertificateNumberCiphertext = null;
            certificate.CertificateNumberHash = null;
        }
        else
        {
            var certificateNumber = request.CertificateNumber.Trim();

            var numberBytes = Encoding.UTF8.GetByteCount(certificateNumber);

            if (numberBytes > MaxPlaintextBytes)
            {
                throw new ArgumentException(
                    "证件号码长度超过允许范围。",
                    nameof(request.CertificateNumber));
            }

            certificate.CertificateNumberCiphertext =
                _cryptoService.EncryptSensitive(certificateNumber);

            certificate.CertificateNumberHash =
                _cryptoService.ComputeIdentityHmac(certificateNumber);
        }

        certificate.FrontFileId = request.FrontFileId;
        certificate.BackFileId = request.BackFileId;
        certificate.IssueDate = request.IssueDate;
        certificate.ExpiryDate = request.ExpiryDate;

        // 被拒绝的证件修改后重新进入未提交状态。
        if (currentStatus == DriverCertificateStatus.Rejected)
        {
            certificate.CertificateStatus =
                DriverCertificateStatus.NotSubmitted;
            certificate.AuditRemark = null;
            certificate.AuditedByUserId = null;
            certificate.AuditedAt = null;
        }

        certificate.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DbUpdateConcurrencyException(
                "司机证件已被其他操作修改，请刷新后重试。");
        }
    }

    public async Task<long> CreateNewVersionAsync(
        long userId,
        long certificateId,
        CreateDriverCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (certificateId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(certificateId));
        }

        ValidateRequest(request);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // 1. 校验用户状态。
        var isActiveUser = await _dbContext.Users
            .AnyAsync(
                x => x.Id == userId && x.UserStatus == UserStatus.Normal,
                cancellationToken);

        if (!isActiveUser)
        {
            throw new InvalidOperationException(
                "用户不存在或当前账号不可用。");
        }

        // 2. 查询原证件及所属司机。
        var originalCertificate = await _dbContext.DriverCertificates
            .Include(x => x.Driver)
            .SingleOrDefaultAsync(
                x => x.Id == certificateId,
                cancellationToken);

        if (originalCertificate is null ||
            originalCertificate.Driver.UserId != userId)
        {
            throw new KeyNotFoundException(
                "司机证件不存在或无权操作。");
        }

        // 3. 必须是当前版本。
        if (!originalCertificate.IsCurrent)
        {
            throw new InvalidOperationException(
                "不能基于历史版本创建新版本。");
        }

        // 4. 校验司机状态。
        if (originalCertificate.Driver.DriverStatus == DriverStatus.Cancelled)
        {
            throw new InvalidOperationException(
                "已注销司机档案不能创建证件新版本。");
        }

        // 5. 新版本必须与原证件属于同一种类型。
        if (request.CertificateType != originalCertificate.CertificateType)
        {
            throw new ArgumentException(
                "新版本的证件类型必须与原证件一致。",
                nameof(request.CertificateType));
        }

        // 未提交或审核拒绝的证件应直接修改原记录。
        // 待审核、审核通过或已过期的证件通过新版本变更。
        if (originalCertificate.CertificateStatus
            is DriverCertificateStatus.NotSubmitted
            or DriverCertificateStatus.Rejected)
        {
            throw new InvalidOperationException(
                "未提交或审核拒绝的证件应直接修改，不需要创建新版本。");
        }

        // 6. 验证附件。
        await EnsureFilesOwnedAsync(
            userId,
            request.FrontFileId,
            request.BackFileId,
            cancellationToken);

        // 7. 证件号码加密及 HMAC。
        var (ciphertext, certificateNumberHash) =
            EncryptCertificateNumber(request.CertificateNumber);

        // 8. 将原版本设置为历史版本。
        // 若原版本仍处于待审核，自动作废：置为已拒绝并写入固定文案，
        // 避免历史版本永久停留在待审核（历史版本不允许审核/修改/提交）。
        originalCertificate.IsCurrent = false;
        originalCertificate.UpdatedAt = DateTime.UtcNow;

        if (originalCertificate.CertificateStatus
            == DriverCertificateStatus.Pending)
        {
            originalCertificate.CertificateStatus =
                DriverCertificateStatus.Rejected;
            originalCertificate.AuditRemark =
                AutoVoidAuditRemark;
            originalCertificate.AuditedByUserId = null;
            originalCertificate.AuditedAt = DateTime.UtcNow;
        }

        // 先保存原版本变更，确保唯一索引不会因新版本插入而冲突。
        await _dbContext.SaveChangesAsync(cancellationToken);

        // 9. 创建新的当前版本。
        var now = DateTime.UtcNow;

        var newCertificate = new DriverCertificate
        {
            CertificateNo = Guid.NewGuid().ToString("N"),
            DriverId = originalCertificate.DriverId,
            CertificateType = originalCertificate.CertificateType,
            CertificateNumberCiphertext = ciphertext,
            CertificateNumberHash = certificateNumberHash,
            FrontFileId = request.FrontFileId,
            BackFileId = request.BackFileId,
            IssueDate = request.IssueDate,
            ExpiryDate = request.ExpiryDate,
            IsCurrent = true,
            CertificateStatus = DriverCertificateStatus.NotSubmitted,
            AuditedByUserId = null,
            AuditedAt = null,
            AuditRemark = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.DriverCertificates.Add(newCertificate);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return newCertificate.Id;
    }

    public async Task SubmitAuditAsync(
        long userId,
        long certificateId,
        byte[] rowVersion,
        CancellationToken cancellationToken = default)
    {
        if (rowVersion is null || rowVersion.Length != 8)
        {
            throw new ArgumentException(
                "证件版本信息无效。",
                nameof(rowVersion));
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var certificate = await _dbContext.DriverCertificates
            .Include(x => x.Driver)
            .SingleOrDefaultAsync(
                x => x.Id == certificateId,
                cancellationToken);

        if (certificate is null || certificate.Driver.UserId != userId)
        {
            throw new KeyNotFoundException("司机证件不存在或无权操作。");
        }

        if (!certificate.IsCurrent)
        {
            throw new InvalidOperationException(
                "历史版本证件不允许提交审核。");
        }

        if (certificate.CertificateStatus is not (
            DriverCertificateStatus.NotSubmitted or
            DriverCertificateStatus.Rejected))
        {
            throw new InvalidOperationException(
                "当前证件状态不允许提交审核。");
        }

        if (!certificate.RowVersion.SequenceEqual(rowVersion))
        {
            throw new DbUpdateConcurrencyException(
                "司机证件已被其他操作修改，请刷新后重试。");
        }

        var now = DateTime.UtcNow;
        var manualAuditEnabled =
            await _configurationReader.IsDriverCertificateManualAuditEnabledAsync(
                cancellationToken);

        if (!manualAuditEnabled)
        {
            // 人工审核未启用（默认状态）：提交即自动审核通过，
            // 不经过待审核态，主表更新在同一事务内完成。
            certificate.CertificateStatus = DriverCertificateStatus.Approved;
            certificate.AuditRemark = AutoApproveAuditRemark;
            certificate.AuditedByUserId = null;
            certificate.AuditedAt = now;
            certificate.UpdatedAt = now;
        }
        else
        {
            certificate.CertificateStatus = DriverCertificateStatus.Pending;
            certificate.AuditedByUserId = null;
            certificate.AuditedAt = null;
            certificate.AuditRemark = null;
            certificate.UpdatedAt = now;
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DbUpdateConcurrencyException(
                "司机证件已被其他操作修改，请刷新后重试。");
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ApproveAsync(
        long auditorUserId,
        long certificateId,
        ReviewDriverCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        await ReviewAsync(
            auditorUserId,
            certificateId,
            request,
            DriverCertificateStatus.Approved,
            cancellationToken);
    }

    public async Task RejectAsync(
        long auditorUserId,
        long certificateId,
        ReviewDriverCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.AuditRemark))
        {
            throw new ArgumentException("审核拒绝必须填写审核意见。");
        }

        await ReviewAsync(
            auditorUserId,
            certificateId,
            request,
            DriverCertificateStatus.Rejected,
            cancellationToken);
    }

    public async Task<DriverCertificateDto?> GetByIdAsync(
        long userId,
        long certificateId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(userId));
        }

        if (certificateId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(certificateId));
        }

        var certificate = await _dbContext.DriverCertificates
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x =>
                    x.Id == certificateId &&
                    x.Driver.UserId == userId,
                cancellationToken);

        if (certificate is null)
        {
            return null;
        }

        return MapToDto(certificate);
    }

    public async Task<DriverCertificateListDto?> GetByDriverAsync(
        long userId,
        long driverId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(userId));
        }

        if (driverId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(driverId));
        }

        // 先验证司机档案存在且归当前用户所有。
        var driverExists = await _dbContext.Drivers
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == driverId && x.UserId == userId,
                cancellationToken);

        if (!driverExists)
        {
            return null;
        }

        // 查询全部版本，包括 IsCurrent=false 的历史版本。
        var certificates = await _dbContext.DriverCertificates
            .AsNoTracking()
            .Where(x => x.DriverId == driverId)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        return new DriverCertificateListDto
        {
            DriverId = driverId,
            Items = certificates
                .Select(MapToDto)
                .ToList()
        };
    }

    /// <summary>
    /// 查询司机证件人工审核开关状态。
    /// 任何账户正常的已认证调用者均可读取开关状态（证件页按开关提示审核口径）；
    /// 当前待审核数量仅对持有 DRIVER_AUDIT 权限的调用者返回，其余调用者返回 0。
    /// </summary>
    public async Task<DriverCertificateToggleStateDto> GetToggleStateAsync(
        long auditorUserId,
        CancellationToken cancellationToken = default)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            auditorUserId,
            cancellationToken);

        var manualAuditEnabled =
            await _configurationReader.IsDriverCertificateManualAuditEnabledAsync(
                cancellationToken);

        var hasAuditPermission = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            auditorUserId,
            PlatformPermissionCodes.DriverAudit,
            cancellationToken);

        var pendingCount = hasAuditPermission
            ? await _dbContext.DriverCertificates
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.IsCurrent &&
                        x.CertificateStatus == DriverCertificateStatus.Pending,
                    cancellationToken)
            : 0;

        return new DriverCertificateToggleStateDto
        {
            ManualAuditEnabled = manualAuditEnabled,
            PendingCount = pendingCount
        };
    }

    public async Task<AutoApprovePendingCertificatesResultDto> AutoApprovePendingAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureDriverAuditPermissionAsync(
            operatorUserId,
            "一键自动通过待审核司机证件",
            null,
            cancellationToken);

        var manualAuditEnabled =
            await _configurationReader.IsDriverCertificateManualAuditEnabledAsync(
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

        // 仅处理当前版本待审核证件；历史版本不允许审核，保持不变。
        var pendingCertificates = await _dbContext.DriverCertificates
            .Where(x =>
                x.IsCurrent &&
                x.CertificateStatus == DriverCertificateStatus.Pending)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        foreach (var certificate in pendingCertificates)
        {
            certificate.CertificateStatus = DriverCertificateStatus.Approved;
            certificate.AuditRemark = AutoApproveAuditRemark;
            certificate.AuditedByUserId = null;
            certificate.AuditedAt = now;
            certificate.UpdatedAt = now;
        }

        _auditLogWriter.Add(new AuditLogEntry
        {
            ActorUserId = operatorUserId,
            ActorType = AuditOperatorType.PlatformAdmin,
            ModuleCode = AuditLogCodes.Modules.Driver,
            ActionCode = AuditLogCodes.Actions.DriverCertificateAuditAutoApprove,
            ResourceType = AuditLogCodes.ResourceTypes.Driver,
            ResourceId = null,
            ActionResult = AuditActionResult.Success,
            ActionSummary = $"人工审核未启用，一键自动通过 {pendingCertificates.Count} 条待审核司机证件。"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AutoApprovePendingCertificatesResultDto
        {
            ApprovedCount = pendingCertificates.Count
        };
    }

    private async Task ReviewAsync(
        long auditorUserId,
        long certificateId,
        ReviewDriverCertificateRequest request,
        DriverCertificateStatus targetStatus,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.RowVersion is null || request.RowVersion.Length != 8)
        {
            throw new ArgumentException(
                "证件版本信息无效。",
                nameof(request.RowVersion));
        }

        await EnsureDriverAuditPermissionAsync(
            auditorUserId,
            targetStatus == DriverCertificateStatus.Approved
                ? "审核通过司机证件"
                : "审核拒绝司机证件",
            certificateId.ToString(),
            cancellationToken);

        var certificate = await _dbContext.DriverCertificates
            .SingleOrDefaultAsync(
                x => x.Id == certificateId,
                cancellationToken);

        if (certificate is null)
        {
            throw new KeyNotFoundException("司机证件不存在。");
        }

        if (!certificate.IsCurrent)
        {
            throw new InvalidOperationException(
                "历史版本证件不允许审核。");
        }

        if (certificate.CertificateStatus != DriverCertificateStatus.Pending)
        {
            throw new InvalidOperationException(
                "证件当前不在待审核状态，不能执行审核。");
        }

        if (!certificate.RowVersion.SequenceEqual(request.RowVersion))
        {
            throw new DbUpdateConcurrencyException(
                "司机证件已被其他操作修改，请刷新后重试。");
        }

        var now = DateTime.UtcNow;

        certificate.CertificateStatus = targetStatus;
        certificate.AuditRemark = string.IsNullOrWhiteSpace(request.AuditRemark)
            ? null
            : request.AuditRemark.Trim();
        certificate.AuditedByUserId = auditorUserId;
        certificate.AuditedAt = now;
        certificate.UpdatedAt = now;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DbUpdateConcurrencyException(
                "司机证件已被其他操作修改，请刷新后重试。");
        }
    }

    private async Task EnsureFilesOwnedAsync(
        long userId,
        long? frontFileId,
        long? backFileId,
        CancellationToken cancellationToken)
    {
        var fileIds = new[] { frontFileId, backFileId }
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .Distinct()
            .ToList();

        if (fileIds.Count == 0)
        {
            return;
        }

        var validCount = await _dbContext.FileRecords
            .AsNoTracking()
            .CountAsync(
                x =>
                    fileIds.Contains(x.Id) &&
                    x.UploadedByUserId == userId &&
                    x.FileCategory == FileCategory.DriverCertificate &&
                    x.FileStatus == FileStatus.Active &&
                    x.DeletedAt == null,
                cancellationToken);

        if (validCount != fileIds.Count)
        {
            throw new InvalidOperationException(
                "证件附件不存在、分类不匹配、已删除或不属于当前用户。");
        }
    }

    private (byte[]? Ciphertext, byte[]? Hash) EncryptCertificateNumber(
        string? certificateNumber)
    {
        if (string.IsNullOrWhiteSpace(certificateNumber))
        {
            return (null, null);
        }

        var plainBytes = Encoding.UTF8.GetByteCount(certificateNumber);

        if (plainBytes > MaxPlaintextBytes)
        {
            throw new ArgumentException(
                "证件号码长度超出允许范围。",
                nameof(certificateNumber));
        }

        return (
            _cryptoService.EncryptSensitive(certificateNumber),
            _cryptoService.ComputeIdentityHmac(certificateNumber));
    }

    private static void ValidateRequest(CreateDriverCertificateRequest request)
    {
        if (!Enum.IsDefined(request.CertificateType))
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.CertificateType),
                "证件类型无效。");
        }

        if (request.IssueDate.HasValue &&
            request.ExpiryDate.HasValue &&
            request.ExpiryDate.Value < request.IssueDate.Value)
        {
            throw new ArgumentException(
                "证件到期日期不能早于签发日期。");
        }

        if (request.CertificateNumber is not null &&
            string.IsNullOrWhiteSpace(request.CertificateNumber))
        {
            throw new ArgumentException(
                "证件号码不能只包含空白字符。",
                nameof(request.CertificateNumber));
        }
    }

    private static void ValidateUpdateRequest(
        UpdateDriverCertificateRequest request)
    {
        if (request.CertificateNumber is not null &&
            string.IsNullOrWhiteSpace(request.CertificateNumber))
        {
            throw new ArgumentException(
                "证件号码不能只包含空白字符。",
                nameof(request.CertificateNumber));
        }

        if (request.ExpiryDate.HasValue &&
            request.IssueDate.HasValue &&
            request.ExpiryDate.Value < request.IssueDate.Value)
        {
            throw new ArgumentException(
                "证件到期日期不能早于签发日期。");
        }
    }

    /// <summary>
    /// 校验审核人具备 DRIVER_AUDIT 权限；不通过时写入失败审计并拒绝。
    /// </summary>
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

        throw new UnauthorizedAccessException("无权执行司机证件审核操作。");
    }

    /// <summary>
    /// 将证件实体映射为详情 DTO。
    /// 仅返回脱敏证件号码，不返回明文、密文及 HMAC。
    /// </summary>
    private DriverCertificateDto MapToDto(DriverCertificate certificate)
    {
        return new DriverCertificateDto
        {
            Id = certificate.Id,
            CertificateNo = certificate.CertificateNo,
            DriverId = certificate.DriverId,
            CertificateType = certificate.CertificateType,
            HasCertificateNumber =
                certificate.CertificateNumberCiphertext is not null,
            MaskedCertificateNumber = MaskCertificateNumber(certificate.CertificateNumberCiphertext),
            FrontFileId = certificate.FrontFileId,
            BackFileId = certificate.BackFileId,
            IssueDate = certificate.IssueDate,
            ExpiryDate = certificate.ExpiryDate,
            IsCurrent = certificate.IsCurrent,
            CertificateStatus = certificate.CertificateStatus,
            AuditedByUserId = certificate.AuditedByUserId,
            AuditedAt = certificate.AuditedAt,
            AuditRemark = certificate.AuditRemark,
            CreatedAt = certificate.CreatedAt,
            UpdatedAt = certificate.UpdatedAt,
            RowVersion = certificate.RowVersion
        };
    }

    /// <summary>
    /// 解密并对证件号码脱敏展示：18 位身份证保留前 6 后 4，其余以星号替代；
    /// 短号码按长度保留首尾字符。解密失败不暴露异常细节，也不返回明文或密文。
    /// </summary>
    private string? MaskCertificateNumber(byte[]? ciphertext)
    {
        if (ciphertext is null || ciphertext.Length == 0)
        {
            return null;
        }

        string plain;
        try
        {
            plain = _cryptoService.DecryptSensitive(ciphertext).Trim();
        }
        catch (Exception)
        {
            return null;
        }

        if (plain.Length == 0)
        {
            return null;
        }

        if (plain.Length <= 4)
        {
            return new string('*', plain.Length);
        }

        if (plain.Length <= 8)
        {
            return plain[..1] + new string('*', plain.Length - 2) + plain[^1..];
        }

        if (plain.Length < 11)
        {
            return plain[..3] + new string('*', plain.Length - 5) + plain[^2..];
        }

        return plain[..6] + new string('*', plain.Length - 10) + plain[^4..];
    }
}
