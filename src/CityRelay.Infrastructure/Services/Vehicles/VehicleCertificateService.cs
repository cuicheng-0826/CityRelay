
using System.Data;
using System.Text;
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
/// 车辆证件管理服务。
/// 证件审核要求操作人持有 VEHICLE_AUDIT 权限。
/// 人工审核开关（VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED）未启用时（默认状态），
/// 提交证件免人工审核自动审核通过。
/// </summary>
public sealed class VehicleCertificateService
    : IVehicleCertificateService
{
    /// <summary>
    /// 人工审核未启用时自动通过的固定审核意见。
    /// </summary>
    public const string AutoApproveAuditRemark = "无需人工审核，系统自动通过";

    private readonly CityRelayDbContext _dbContext;
    private readonly SecurityCryptoService _cryptoService;
    private readonly AuditLogWriter _auditLogWriter;
    private readonly SystemConfigurationReader _configurationReader;

    public VehicleCertificateService(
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

    /// <summary>
    /// 新增车辆证件。
    /// </summary>
    public async Task<long> CreateAsync(
        long ownerUserId,
        long vehicleId,
        CreateVehicleCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (ownerUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerUserId));
        }

        if (vehicleId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(vehicleId));
        }

        ValidateRequest(request);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // 1. 验证用户状态。
        var isActiveUser = await _dbContext.Users
            .AnyAsync(
                x => x.Id == ownerUserId && x.UserStatus == UserStatus.Normal,
                cancellationToken);

        if (!isActiveUser)
        {
            throw new InvalidOperationException(
                "用户不存在或当前账号不可用。");
        }

        // 2. 验证车辆归属及状态。
        var vehicle = await _dbContext.Vehicles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x =>
                    x.Id == vehicleId &&
                    x.OwnerUserId == ownerUserId,
                cancellationToken);

        if (vehicle is null)
        {
            throw new KeyNotFoundException(
                "车辆不存在或无权操作。");
        }

        if (vehicle.VehicleStatus != VehicleStatus.Normal)
        {
            throw new InvalidOperationException(
                "只有正常状态的车辆才能新增证件。");
        }

        // 3. 验证附件。
        if (request.FileId.HasValue)
        {
            var isValidFile = await _dbContext.FileRecords
                .AnyAsync(
                    x =>
                        x.Id == request.FileId.Value &&
                        x.UploadedByUserId == ownerUserId &&
                        x.FileStatus == FileStatus.Active &&
                        x.DeletedAt == null,
                    cancellationToken);

            if (!isValidFile)
            {
                throw new InvalidOperationException(
                    "证件附件不存在、已删除或不属于当前用户。");
            }
        }

        // 4. 同一车辆、同一证件类型只允许一个当前版本。
        var hasCurrentCertificate =
            await _dbContext.VehicleCertificates
                .AnyAsync(
                    x =>
                        x.VehicleId == vehicleId &&
                        x.CertificateType == (byte)request.CertificateType &&
                        x.IsCurrent,
                    cancellationToken);

        if (hasCurrentCertificate)
        {
            throw new InvalidOperationException(
                "该车辆已存在当前证件版本，请使用证件版本管理功能。");
        }

        // 5. 证件号码加密及 HMAC。
        byte[]? ciphertext = null;
        byte[]? certificateNumberHash = null;

        var certificateNumber =
            request.CertificateNumber?.Trim();

        if (!string.IsNullOrWhiteSpace(certificateNumber))
        {
            // 数据库密文列为 varbinary(512)。
            // AES-GCM 密文包含 12 字节 nonce、16 字节 tag 和正文。
            var plainBytes =
                Encoding.UTF8.GetByteCount(certificateNumber);

            if (plainBytes > 484)
            {
                throw new ArgumentException(
                    "证件号码长度超出允许范围。",
                    nameof(request.CertificateNumber));
            }

            ciphertext =
                _cryptoService.EncryptSensitive(certificateNumber);

            certificateNumberHash =
                _cryptoService.ComputeIdentityHmac(certificateNumber);
        }

        // 6. 创建证件记录。
        var now = DateTime.UtcNow;

        var certificate = new VehicleCertificate
        {
            CertificateNo = Guid.NewGuid().ToString("N"),
            VehicleId = vehicleId,
            CertificateType = (byte)request.CertificateType,
            CertificateNumberCiphertext = ciphertext,
            CertificateNumberHash = certificateNumberHash,
            FileId = request.FileId,
            IssueDate = request.IssueDate,
            ExpiryDate = request.ExpiryDate,
            IsCurrent = true,
            CertificateStatus =
                (byte)VehicleCertificateStatus.NotSubmitted,
            AuditedByUserId = null,
            AuditedAt = null,
            AuditRemark = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.VehicleCertificates.Add(certificate);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return certificate.Id;
    }
    /// <summary>
    ///  修改证件。
    /// </summary>
    /// <param name="ownerUserId"></param>
    /// <param name="certificateId"></param>
    /// <param name="request"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="KeyNotFoundException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    /// <exception cref="DbUpdateConcurrencyException"></exception>
    public async Task UpdateAsync(
    long ownerUserId,
    long certificateId,
    UpdateVehicleCertificateRequest request,
    CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (ownerUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerUserId));
        }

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
            .FirstOrDefaultAsync(
                x => x.Id == ownerUserId,
                cancellationToken);

        if (user is null)
        {
            throw new KeyNotFoundException("用户不存在。");
        }

        if (user.UserStatus != UserStatus.Normal)
        {
            throw new InvalidOperationException("当前用户状态不可操作车辆证件。");
        }

        var certificate = await _dbContext.VehicleCertificates
            .Include(x => x.Vehicle)
            .FirstOrDefaultAsync(
                x => x.Id == certificateId,
                cancellationToken);

        if (certificate is null ||
            certificate.Vehicle.OwnerUserId != ownerUserId)
        {
            throw new KeyNotFoundException("车辆证件不存在或无权操作。");
        }

        if (!certificate.IsCurrent)
        {
            throw new InvalidOperationException("历史版本证件不允许修改。");
        }

        if (certificate.Vehicle.VehicleStatus != VehicleStatus.Normal)
        {
            throw new InvalidOperationException("车辆当前状态不允许修改证件。");
        }

        // 只允许修改未提交或审核拒绝的证件。
        var currentStatus = (VehicleCertificateStatus)certificate.CertificateStatus;

        if (currentStatus is not VehicleCertificateStatus.NotSubmitted
            and not VehicleCertificateStatus.Rejected)
        {
            throw new InvalidOperationException(
                "当前证件状态不允许修改，请通过创建新版本进行变更。");
        }

        // 在修改任何字段之前，先检查客户端提交的 RowVersion。
        if (!certificate.RowVersion.SequenceEqual(request.RowVersion))
        {
            throw new DbUpdateConcurrencyException(
                "车辆证件已被其他操作修改，请刷新后重试。");
        }

        // 附件校验。
        if (request.FileId.HasValue)
        {
            var file = await _dbContext.FileRecords
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == request.FileId.Value,
                    cancellationToken);

            if (file is null ||
                file.UploadedByUserId != ownerUserId ||
                file.FileStatus != FileStatus.Active ||
                file.DeletedAt.HasValue)
            {
                throw new InvalidOperationException(
                    "证件附件不存在、已失效或不属于当前用户。");
            }
        }

        // 更新证件号码：null 表示清空证件号码。
        if (request.CertificateNumber is null)
        {
            certificate.CertificateNumberCiphertext = null;
            certificate.CertificateNumberHash = null;
        }
        else
        {
            var certificateNumber = request.CertificateNumber.Trim();

            var numberBytes = System.Text.Encoding.UTF8.GetByteCount(
                certificateNumber);

            // 密文列最大 512 字节，其中 nonce 占 12 字节，tag 占 16 字节。
            if (numberBytes > 484)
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

        certificate.FileId = request.FileId;
        certificate.IssueDate = request.IssueDate;
        certificate.ExpiryDate = request.ExpiryDate;

        // 被拒绝的证件修改后重新进入未提交状态，并清空上一次审核信息。
        if (currentStatus == VehicleCertificateStatus.Rejected)
        {
            certificate.CertificateStatus =
                (byte)VehicleCertificateStatus.NotSubmitted;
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
                "车辆证件已被其他操作修改，请刷新后重试。");
        }
    }

    /// <summary>
    /// 创建证件新版本。
    /// 后续阶段实现。
    /// </summary>

    /// <summary>
    /// 为已有车辆证件创建新版本。
    /// 原版本保留为历史记录，新版本成为当前版本。
    /// </summary>
    public async Task<long> CreateNewVersionAsync(
        long ownerUserId,
        long certificateId,
        CreateVehicleCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (ownerUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerUserId));
        }

        if (certificateId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(certificateId));
        }

        ValidateRequest(request);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // 1. 验证用户状态。
        var isActiveUser = await _dbContext.Users
            .AnyAsync(
                x => x.Id == ownerUserId && x.UserStatus == UserStatus.Normal,
                cancellationToken);

        if (!isActiveUser)
        {
            throw new InvalidOperationException(
                "用户不存在或当前账号不可用。");
        }

        // 2. 查询原证件及所属车辆。
        var originalCertificate = await _dbContext.VehicleCertificates
            .Include(x => x.Vehicle)
            .SingleOrDefaultAsync(
                x => x.Id == certificateId,
                cancellationToken);

        if (originalCertificate is null ||
            originalCertificate.Vehicle.OwnerUserId != ownerUserId)
        {
            throw new KeyNotFoundException(
                "车辆证件不存在或无权操作。");
        }

        // 3. 必须是当前版本。
        if (!originalCertificate.IsCurrent)
        {
            throw new InvalidOperationException(
                "不能基于历史版本创建新版本。");
        }

        // 4. 验证车辆状态。
        if (originalCertificate.Vehicle.VehicleStatus !=
            VehicleStatus.Normal)
        {
            throw new InvalidOperationException(
                "只有正常状态的车辆才能创建证件新版本。");
        }

        // 5. 新版本必须与原证件属于同一种类型。
        if ((byte)request.CertificateType !=
            originalCertificate.CertificateType)
        {
            throw new ArgumentException(
                "新版本的证件类型必须与原证件一致。",
                nameof(request.CertificateType));
        }

        // 未提交或审核拒绝的证件应直接修改原记录。
        // 待审核、审核通过或已过期的证件通过新版本变更。
        var originalStatus =
            (VehicleCertificateStatus)originalCertificate.CertificateStatus;

        if (originalStatus is VehicleCertificateStatus.NotSubmitted
            or VehicleCertificateStatus.Rejected)
        {
            throw new InvalidOperationException(
                "未提交或审核拒绝的证件应直接修改，不需要创建新版本。");
        }

        // 6. 验证附件。
        if (request.FileId.HasValue)
        {
            var isValidFile = await _dbContext.FileRecords
                .AnyAsync(
                    x =>
                        x.Id == request.FileId.Value &&
                        x.UploadedByUserId == ownerUserId &&
                        x.FileStatus == FileStatus.Active &&
                        x.DeletedAt == null,
                    cancellationToken);

            if (!isValidFile)
            {
                throw new InvalidOperationException(
                    "证件附件不存在、已删除或不属于当前用户。");
            }
        }

        // 7. 证件号码加密及 HMAC。
        byte[]? ciphertext = null;
        byte[]? certificateNumberHash = null;

        var certificateNumber = request.CertificateNumber?.Trim();

        if (!string.IsNullOrWhiteSpace(certificateNumber))
        {
            var plainBytes =
                Encoding.UTF8.GetByteCount(certificateNumber);

            if (plainBytes > 484)
            {
                throw new ArgumentException(
                    "证件号码长度超出允许范围。",
                    nameof(request.CertificateNumber));
            }

            ciphertext =
                _cryptoService.EncryptSensitive(certificateNumber);

            certificateNumberHash =
                _cryptoService.ComputeIdentityHmac(certificateNumber);
        }

        // 8. 将原版本设置为历史版本。
        originalCertificate.IsCurrent = false;
        originalCertificate.UpdatedAt = DateTime.UtcNow;

        // 先保存原版本变更，确保唯一索引不会因新版本插入而冲突。
        await _dbContext.SaveChangesAsync(cancellationToken);

        // 9. 创建新的当前版本。
        var now = DateTime.UtcNow;

        var newCertificate = new VehicleCertificate
        {
            CertificateNo = Guid.NewGuid().ToString("N"),
            VehicleId = originalCertificate.VehicleId,
            CertificateType = originalCertificate.CertificateType,

            CertificateNumberCiphertext = ciphertext,
            CertificateNumberHash = certificateNumberHash,

            FileId = request.FileId,
            IssueDate = request.IssueDate,
            ExpiryDate = request.ExpiryDate,

            IsCurrent = true,
            CertificateStatus =
                (byte)VehicleCertificateStatus.NotSubmitted,

            AuditedByUserId = null,
            AuditedAt = null,
            AuditRemark = null,

            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.VehicleCertificates.Add(newCertificate);

        await _dbContext.SaveChangesAsync(cancellationToken);

        // 10. 提交事务。
        await transaction.CommitAsync(cancellationToken);

        return newCertificate.Id;
    }


    /// <summary>
    /// 查询证件详情。
    /// 后续阶段实现。
    /// </summary>
    /// <summary>
    /// 查询证件详情。
    /// 仅允许所属车辆所有人访问。
    /// </summary>
    public async Task<VehicleCertificateDto?> GetByIdAsync(
        long ownerUserId,
        long certificateId,
        CancellationToken cancellationToken = default)
    {
        if (ownerUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerUserId));
        }

        if (certificateId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(certificateId));
        }

        var certificate = await _dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x =>
                    x.Id == certificateId &&
                    x.Vehicle.OwnerUserId == ownerUserId,
                cancellationToken);

        if (certificate is null)
        {
            return null;
        }

        return MapToDto(certificate);
    }

    /// <summary>
    /// 查询车辆全部证件版本。
    /// 包含当前版本和历史版本。
    /// </summary>
    public async Task<VehicleCertificateListDto?> GetByVehicleAsync(
        long ownerUserId,
        long vehicleId,
        CancellationToken cancellationToken = default)
    {
        if (ownerUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerUserId));
        }

        if (vehicleId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(vehicleId));
        }

        // 先验证车辆存在且归当前用户所有。
        var vehicleExists = await _dbContext.Vehicles
            .AsNoTracking()
            .AnyAsync(
                x =>
                    x.Id == vehicleId &&
                    x.OwnerUserId == ownerUserId,
                cancellationToken);

        if (!vehicleExists)
        {
            return null;
        }

        // 查询全部版本，包括 IsCurrent=false 的历史版本。
        var certificates = await _dbContext.VehicleCertificates
            .AsNoTracking()
            .Where(x => x.VehicleId == vehicleId&&x.Vehicle.OwnerUserId==ownerUserId)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        return new VehicleCertificateListDto
        {
            VehicleId = vehicleId,
            Items = certificates
                .Select(MapToDto)
                .ToList()
        };
    }

    /// <summary>
    /// 提交车辆证件审核。
    /// 仅当前版本、未提交或审核拒绝的证件允许提交；车辆须为正常状态。
    /// </summary>
    public async Task SubmitAuditAsync(
        long ownerUserId,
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

        var certificate = await _dbContext.VehicleCertificates
            .Include(x => x.Vehicle)
            .SingleOrDefaultAsync(
                x => x.Id == certificateId,
                cancellationToken);

        if (certificate is null ||
            certificate.Vehicle.OwnerUserId != ownerUserId)
        {
            throw new KeyNotFoundException("车辆证件不存在或无权操作。");
        }

        if (!certificate.IsCurrent)
        {
            throw new InvalidOperationException(
                "历史版本证件不允许提交审核。");
        }

        if (certificate.Vehicle.VehicleStatus != VehicleStatus.Normal)
        {
            throw new InvalidOperationException(
                "车辆当前状态不允许提交证件审核。");
        }

        if (certificate.CertificateStatus is not (
            (byte)VehicleCertificateStatus.NotSubmitted or
            (byte)VehicleCertificateStatus.Rejected))
        {
            throw new InvalidOperationException(
                "当前证件状态不允许提交审核。");
        }

        if (!certificate.RowVersion.SequenceEqual(rowVersion))
        {
            throw new DbUpdateConcurrencyException(
                "车辆证件已被其他操作修改，请刷新后重试。");
        }

        var now = DateTime.UtcNow;
        var manualAuditEnabled =
            await _configurationReader.IsVehicleCertificateManualAuditEnabledAsync(
                cancellationToken);

        if (!manualAuditEnabled)
        {
            // 人工审核未启用（默认状态）：提交即自动审核通过，
            // 不经过待审核态。
            certificate.CertificateStatus =
                (byte)VehicleCertificateStatus.Approved;
            certificate.AuditRemark = AutoApproveAuditRemark;
            certificate.AuditedByUserId = null;
            certificate.AuditedAt = now;
            certificate.UpdatedAt = now;
        }
        else
        {
            certificate.CertificateStatus =
                (byte)VehicleCertificateStatus.Pending;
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
                "车辆证件已被其他操作修改，请刷新后重试。");
        }
    }

    /// <summary>
    /// 审核通过车辆证件。要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    public Task ApproveAsync(
        long auditorUserId,
        long certificateId,
        ReviewVehicleCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        return ReviewAsync(
            auditorUserId,
            certificateId,
            request,
            VehicleCertificateStatus.Approved,
            cancellationToken);
    }

    /// <summary>
    /// 审核拒绝车辆证件。要求操作人持有 VEHICLE_AUDIT 权限，且必须填写审核意见。
    /// </summary>
    public Task RejectAsync(
        long auditorUserId,
        long certificateId,
        ReviewVehicleCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.AuditRemark))
        {
            throw new ArgumentException("审核拒绝必须填写审核意见。");
        }

        return ReviewAsync(
            auditorUserId,
            certificateId,
            request,
            VehicleCertificateStatus.Rejected,
            cancellationToken);
    }

    /// <summary>
    /// 分页查询待审核车辆证件。要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    public async Task<PendingVehicleCertificateAuditPageDto> GetPendingPageAsync(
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
            "查询待审核车辆证件",
            null,
            cancellationToken);

        var query = _dbContext.VehicleCertificates
            .AsNoTracking()
            .Where(x =>
                x.IsCurrent &&
                x.CertificateStatus == (byte)VehicleCertificateStatus.Pending);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.UpdatedAt)
            .ThenBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new PendingVehicleCertificateAuditItemDto
            {
                Id = x.Id,
                CertificateNo = x.CertificateNo,
                VehicleId = x.VehicleId,
                VehicleNo = x.Vehicle.VehicleNo,
                PlateNumber = x.Vehicle.PlateNumber,
                OwnerUserId = x.Vehicle.OwnerUserId,
                CertificateType =
                    (VehicleCertificateType)x.CertificateType,
                HasCertificateNumber =
                    x.CertificateNumberCiphertext != null,
                IssueDate = x.IssueDate,
                ExpiryDate = x.ExpiryDate,
                CertificateStatus =
                    (VehicleCertificateStatus)x.CertificateStatus,
                UpdatedAt = x.UpdatedAt,
                RowVersion = x.RowVersion
            })
            .ToListAsync(cancellationToken);

        return new PendingVehicleCertificateAuditPageDto
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    /// <summary>
    /// <summary>
    /// 查询车辆证件人工审核开关状态。
    /// 任何账户正常的已认证调用者均可读取开关状态（证件页按开关提示审核口径）；
    /// 当前待审核数量仅对持有 VEHICLE_AUDIT 权限的调用者返回，其余调用者返回 0。
    /// </summary>
    public async Task<VehicleCertificateToggleStateDto> GetToggleStateAsync(
        long auditorUserId,
        CancellationToken cancellationToken = default)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            auditorUserId,
            cancellationToken);

        var manualAuditEnabled =
            await _configurationReader.IsVehicleCertificateManualAuditEnabledAsync(
                cancellationToken);

        var hasAuditPermission = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            auditorUserId,
            PlatformPermissionCodes.VehicleAudit,
            cancellationToken);

        var pendingCount = hasAuditPermission
            ? await _dbContext.VehicleCertificates
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.IsCurrent &&
                        x.CertificateStatus == (byte)VehicleCertificateStatus.Pending,
                    cancellationToken)
            : 0;

        return new VehicleCertificateToggleStateDto
        {
            ManualAuditEnabled = manualAuditEnabled,
            PendingCount = pendingCount
        };
    }

    /// <summary>
    /// 一键自动通过存量待审核车辆证件（仅当前版本）。
    /// </summary>
    public async Task<AutoApprovePendingVehicleCertificatesResultDto> AutoApprovePendingAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureVehicleAuditPermissionAsync(
            operatorUserId,
            "一键自动通过待审核车辆证件",
            null,
            cancellationToken);

        var manualAuditEnabled =
            await _configurationReader.IsVehicleCertificateManualAuditEnabledAsync(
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
        var pendingCertificates = await _dbContext.VehicleCertificates
            .Where(x =>
                x.IsCurrent &&
                x.CertificateStatus == (byte)VehicleCertificateStatus.Pending)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        foreach (var certificate in pendingCertificates)
        {
            certificate.CertificateStatus =
                (byte)VehicleCertificateStatus.Approved;
            certificate.AuditRemark = AutoApproveAuditRemark;
            certificate.AuditedByUserId = null;
            certificate.AuditedAt = now;
            certificate.UpdatedAt = now;
        }

        _auditLogWriter.Add(new AuditLogEntry
        {
            ActorUserId = operatorUserId,
            ActorType = AuditOperatorType.PlatformAdmin,
            ModuleCode = AuditLogCodes.Modules.Vehicle,
            ActionCode = AuditLogCodes.Actions.VehicleCertificateAuditAutoApprove,
            ResourceType = AuditLogCodes.ResourceTypes.Vehicle,
            ResourceId = null,
            ActionResult = AuditActionResult.Success,
            ActionSummary = $"人工审核未启用，一键自动通过 {pendingCertificates.Count} 条待审核车辆证件。"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AutoApprovePendingVehicleCertificatesResultDto
        {
            ApprovedCount = pendingCertificates.Count
        };
    }

    private async Task ReviewAsync(
        long auditorUserId,
        long certificateId,
        ReviewVehicleCertificateRequest request,
        VehicleCertificateStatus targetStatus,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.RowVersion is null || request.RowVersion.Length != 8)
        {
            throw new ArgumentException(
                "证件版本信息无效。",
                nameof(request.RowVersion));
        }

        await EnsureVehicleAuditPermissionAsync(
            auditorUserId,
            targetStatus == VehicleCertificateStatus.Approved
                ? "审核通过车辆证件"
                : "审核拒绝车辆证件",
            certificateId.ToString(),
            cancellationToken);

        var certificate = await _dbContext.VehicleCertificates
            .SingleOrDefaultAsync(
                x => x.Id == certificateId,
                cancellationToken);

        if (certificate is null)
        {
            throw new KeyNotFoundException("车辆证件不存在。");
        }

        if (!certificate.IsCurrent)
        {
            throw new InvalidOperationException(
                "历史版本证件不允许审核。");
        }

        if ((VehicleCertificateStatus)certificate.CertificateStatus !=
            VehicleCertificateStatus.Pending)
        {
            throw new InvalidOperationException(
                "证件当前不在待审核状态，不能执行审核。");
        }

        if (!certificate.RowVersion.SequenceEqual(request.RowVersion))
        {
            throw new DbUpdateConcurrencyException(
                "车辆证件已被其他操作修改，请刷新后重试。");
        }

        var now = DateTime.UtcNow;

        certificate.CertificateStatus = (byte)targetStatus;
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
                "车辆证件已被其他操作修改，请刷新后重试。");
        }
    }

    /// <summary>
    /// 校验审核人具备 VEHICLE_AUDIT 权限；不通过时写入失败审计并拒绝。
    /// </summary>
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

        throw new UnauthorizedAccessException("无权执行车辆证件审核操作。");
    }

    private static void ValidateRequest(
        CreateVehicleCertificateRequest request)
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
    UpdateVehicleCertificateRequest request)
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
    /// 将证件实体映射为详情 DTO。
    /// 不返回证件号码密文及 HMAC。
    /// </summary>
    private static VehicleCertificateDto MapToDto(
        VehicleCertificate certificate)
    {
        return new VehicleCertificateDto
        {
            Id = certificate.Id,
            CertificateNo = certificate.CertificateNo,
            VehicleId = certificate.VehicleId,
            CertificateType =
                (VehicleCertificateType)certificate.CertificateType,
            HasCertificateNumber =
                certificate.CertificateNumberCiphertext is not null,
            FileId = certificate.FileId,
            IssueDate = certificate.IssueDate,
            ExpiryDate = certificate.ExpiryDate,
            IsCurrent = certificate.IsCurrent,
            CertificateStatus =
                (VehicleCertificateStatus)certificate.CertificateStatus,
            AuditedByUserId = certificate.AuditedByUserId,
            AuditedAt = certificate.AuditedAt,
            AuditRemark = certificate.AuditRemark,
            CreatedAt = certificate.CreatedAt,
            UpdatedAt = certificate.UpdatedAt,
            RowVersion = certificate.RowVersion
        };
    }
}
