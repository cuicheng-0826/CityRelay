
using System.Data;
using System.Text;
using CityRelay.Application.Vehicles;
using CityRelay.Application.Vehicles.Models;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Vehicles;

/// <summary>
/// 车辆证件管理服务。
/// </summary>
public sealed class VehicleCertificateService
    : IVehicleCertificateService
{
    private readonly CityRelayDbContext _dbContext;
    private readonly SecurityCryptoService _cryptoService;

    public VehicleCertificateService(
        CityRelayDbContext dbContext,
        SecurityCryptoService cryptoService)
    {
        _dbContext = dbContext;
        _cryptoService = cryptoService;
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
                x => x.Id == ownerUserId && x.UserStatus == 1,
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

        if (vehicle.VehicleStatus != (byte)VehicleStatus.Normal)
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
                        x.FileStatus == 1 &&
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
    /// 修改证件。
    /// 后续阶段实现。
    /// </summary>
    public Task UpdateAsync(
        long ownerUserId,
        long certificateId,
        UpdateVehicleCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException(
            "DB05-03-03 实现证件修改功能。");
    }

    /// <summary>
    /// 创建证件新版本。
    /// 后续阶段实现。
    /// </summary>
    public Task<long> CreateNewVersionAsync(
        long ownerUserId,
        long certificateId,
        CreateVehicleCertificateRequest request,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException(
            "DB05-03-04 实现证件版本管理功能。");
    }

    /// <summary>
    /// 查询证件详情。
    /// 后续阶段实现。
    /// </summary>
    public Task<VehicleCertificateDto?> GetByIdAsync(
        long ownerUserId,
        long certificateId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException(
            "DB05-03-05 实现证件详情查询。");
    }

    /// <summary>
    /// 查询车辆证件及历史版本。
    /// 后续阶段实现。
    /// </summary>
    public Task<VehicleCertificateListDto?> GetByVehicleAsync(
        long ownerUserId,
        long vehicleId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException(
            "DB05-03-05 实现车辆证件列表查询。");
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
}
