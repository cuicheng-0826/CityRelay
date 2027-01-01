
using CityRelay.Application.Vehicles.Models;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Configs;
using CityRelay.Infrastructure.Services.Vehicles;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Security.Cryptography;
using System.Text;

namespace CityRelay.IntegrationTests.Vehicles;

[TestClass]
[DoNotParallelize]
public class VehicleCertificateServiceTests
{
    private static SqlServerTestDatabase? _database;

    [ClassInitialize]
    public static async Task ClassInitialize(TestContext context)
    {
        if (SqlServerTestDatabase.IsConfigured)
        {
            _database = await SqlServerTestDatabase.CreateAsync();
        }
    }

    [ClassCleanup]
    public static async Task ClassCleanup()
    {
        if (_database is not null)
        {
            await _database.DisposeAsync();
            _database = null;
        }
    }

    // =========================================================
    // 新增证件
    // =========================================================

    [TestMethod]
    public async Task CreateAsync_WithValidRequest_ShouldCreateCertificate()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var service = CreateService(db);

        var certificateId = await service.CreateAsync(
            ownerUserId,
            vehicleId,
            new CreateVehicleCertificateRequest
            {
                CertificateType =
                    VehicleCertificateType.VehicleLicense,
                CertificateNumber = "粤B123456",
                IssueDate = new DateOnly(2025, 1, 1),
                ExpiryDate = new DateOnly(2027, 1, 1)
            });

        var certificate = await db.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.IsTrue(certificateId > 0);
        Assert.AreEqual(vehicleId, certificate.VehicleId);

        Assert.AreEqual(
            (byte)VehicleCertificateType.VehicleLicense,
            certificate.CertificateType);

        Assert.IsTrue(certificate.IsCurrent);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.NotSubmitted,
            certificate.CertificateStatus);

        Assert.IsNotNull(certificate.CertificateNumberCiphertext);
        Assert.IsNotNull(certificate.CertificateNumberHash);

        Assert.IsNull(certificate.AuditedByUserId);
        Assert.IsNull(certificate.AuditedAt);
        Assert.IsNull(certificate.AuditRemark);

        Assert.AreEqual(
            new DateOnly(2025, 1, 1),
            certificate.IssueDate);

        Assert.AreEqual(
            new DateOnly(2027, 1, 1),
            certificate.ExpiryDate);
    }

    [TestMethod]
    public async Task CreateAsync_WithCertificateNumber_ShouldStoreEncryptedValueAndHash()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var service = CreateService(db);

        const string certificateNumber = "粤B123456";

        var certificateId = await service.CreateAsync(
            ownerUserId,
            vehicleId,
            new CreateVehicleCertificateRequest
            {
                CertificateType =
                    VehicleCertificateType.VehicleLicense,
                CertificateNumber = certificateNumber
            });

        var certificate = await db.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.IsNotNull(certificate.CertificateNumberCiphertext);
        Assert.IsNotNull(certificate.CertificateNumberHash);

        // 密文不能直接等于明文 UTF-8 字节。
        CollectionAssert.AreNotEqual(
            Encoding.UTF8.GetBytes(certificateNumber),
            certificate.CertificateNumberCiphertext);

        // HMAC 应当与相同密钥计算出的结果一致。
        var crypto = CreateCryptoService();

        var expectedHash =
            crypto.ComputeIdentityHmac(certificateNumber);

        CollectionAssert.AreEqual(
            expectedHash,
            certificate.CertificateNumberHash);
    }

    [TestMethod]
    public async Task CreateAsync_WithoutCertificateNumber_ShouldStoreNullCiphertextAndHash()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var service = CreateService(db);

        var certificateId = await service.CreateAsync(
            ownerUserId,
            vehicleId,
            new CreateVehicleCertificateRequest
            {
                CertificateType =
                    VehicleCertificateType.VehicleLicense
            });

        var certificate = await db.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.IsNull(certificate.CertificateNumberCiphertext);
        Assert.IsNull(certificate.CertificateNumberHash);
    }

    // =========================================================
    // 用户及车辆权限
    // =========================================================

    [TestMethod]
    public async Task CreateAsync_WithInactiveUser_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(
            db,
            userStatus: UserStatus.Disabled);

        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateAsync(
                ownerUserId,
                vehicleId,
                CreateRequest()));
    }

    [TestMethod]
    public async Task CreateAsync_ByOtherUser_ShouldThrowKeyNotFoundException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var otherUserId = await CreateUserAsync(db);

        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => service.CreateAsync(
                otherUserId,
                vehicleId,
                CreateRequest()));
    }

    [TestMethod]
    public async Task CreateAsync_WithDisabledVehicle_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var vehicle = await db.Vehicles
            .SingleAsync(x => x.Id == vehicleId);

        vehicle.VehicleStatus = VehicleStatus.Disabled;

        await db.SaveChangesAsync();

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateAsync(
                ownerUserId,
                vehicleId,
                CreateRequest()));
    }

    // =========================================================
    // 附件权限及有效性
    // =========================================================

    [TestMethod]
    public async Task CreateAsync_WithValidFile_ShouldAssociateFile()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var fileId = await CreateFileAsync(db, ownerUserId);

        var service = CreateService(db);

        var certificateId = await service.CreateAsync(
            ownerUserId,
            vehicleId,
            new CreateVehicleCertificateRequest
            {
                CertificateType =
                    VehicleCertificateType.VehicleLicense,
                FileId = fileId
            });

        var certificate = await db.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(fileId, certificate.FileId);
    }

    [TestMethod]
    public async Task CreateAsync_WithFileUploadedByOtherUser_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var otherUserId = await CreateUserAsync(db);

        var vehicleId = await CreateVehicleAsync(db, ownerUserId);
        var fileId = await CreateFileAsync(db, otherUserId);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateAsync(
                ownerUserId,
                vehicleId,
                new CreateVehicleCertificateRequest
                {
                    CertificateType =
                        VehicleCertificateType.VehicleLicense,
                    FileId = fileId
                }));
    }

    [TestMethod]
    public async Task CreateAsync_WithDeletedFile_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var fileId = await CreateFileAsync(
            db,
            ownerUserId,
            fileStatus: FileStatus.Deleted);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateAsync(
                ownerUserId,
                vehicleId,
                new CreateVehicleCertificateRequest
                {
                    CertificateType =
                        VehicleCertificateType.VehicleLicense,
                    FileId = fileId
                }));
    }

    [TestMethod]
    public async Task CreateAsync_WithNonexistentFile_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateAsync(
                ownerUserId,
                vehicleId,
                new CreateVehicleCertificateRequest
                {
                    CertificateType =
                        VehicleCertificateType.VehicleLicense,
                    FileId = long.MaxValue
                }));
    }

    // =========================================================
    // 证件类型、日期及重复检查
    // =========================================================

    [TestMethod]
    public async Task CreateAsync_WithInvalidCertificateType_ShouldThrowArgumentOutOfRangeException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.CreateAsync(
                ownerUserId,
                vehicleId,
                new CreateVehicleCertificateRequest
                {
                    CertificateType =
                        (VehicleCertificateType)99
                }));
    }

    [TestMethod]
    public async Task CreateAsync_WithExpiryDateEarlierThanIssueDate_ShouldThrowArgumentException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.CreateAsync(
                ownerUserId,
                vehicleId,
                new CreateVehicleCertificateRequest
                {
                    CertificateType =
                        VehicleCertificateType.VehicleLicense,
                    IssueDate = new DateOnly(2027, 1, 1),
                    ExpiryDate = new DateOnly(2026, 1, 1)
                }));
    }

    [TestMethod]
    public async Task CreateAsync_WithWhitespaceCertificateNumber_ShouldThrowArgumentException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.CreateAsync(
                ownerUserId,
                vehicleId,
                new CreateVehicleCertificateRequest
                {
                    CertificateType =
                        VehicleCertificateType.VehicleLicense,
                    CertificateNumber = "   "
                }));
    }

    [TestMethod]
    public async Task CreateAsync_WithDuplicateCurrentCertificateType_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var service = CreateService(db);

        await service.CreateAsync(
            ownerUserId,
            vehicleId,
            CreateRequest());

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateAsync(
                ownerUserId,
                vehicleId,
                CreateRequest()));
    }

    /// <summary>
    /// 修改未提交证件
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenCertificateNotSubmitted_ShouldUpdateCertificate()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext,
            ownerId,
            vehicleId,
            certificateStatus: 1);

        var oldRowVersion = await GetCertificateRowVersionAsync(
            GetDatabase().DbContext,
            certificateId);

        var request = CreateUpdateRequest(
            oldRowVersion,
            certificateNumber: "NEW-CERT-001");

        await CreateService(GetDatabase().DbContext).UpdateAsync(
            ownerId,
            certificateId,
            request);

        await using var verifyDb = GetDatabase().CreateDbContext();

        var certificate = await verifyDb.VehicleCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.NotSubmitted,
            certificate.CertificateStatus);

        Assert.IsNotNull(certificate.CertificateNumberCiphertext);
        Assert.IsNotNull(certificate.CertificateNumberHash);
        Assert.IsFalse(oldRowVersion.SequenceEqual(certificate.RowVersion));
    }

    /// <summary>
    /// 修改审核拒绝证件后恢复未提交状态
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenCertificateRejected_ShouldResetStatusToNotSubmitted()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext,
            ownerId,
            vehicleId,
            certificateStatus: 4);

        var request = CreateUpdateRequest(
            await GetCertificateRowVersionAsync(
                GetDatabase().DbContext, certificateId));

        await CreateService(GetDatabase().DbContext).UpdateAsync(
            ownerId,
            certificateId,
            request);

        await using var verifyDb = GetDatabase().CreateDbContext();

        var certificate = await verifyDb.VehicleCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.NotSubmitted,
            certificate.CertificateStatus);
    }

    /// <summary>
    /// 修改证件号码后重新生成密文和 HMAC
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenCertificateNumberChanged_ShouldRegenerateCiphertextAndHash()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext, ownerId, vehicleId);

        var originalCiphertext = new byte[] { 1, 2, 3 };
        var originalHash = new byte[32];

        await using (var setupDb = GetDatabase().CreateDbContext())
        {
            var certificate = await setupDb.VehicleCertificates
                .SingleAsync(x => x.Id == certificateId);

            certificate.CertificateNumberCiphertext = originalCiphertext;
            certificate.CertificateNumberHash = originalHash;

            await setupDb.SaveChangesAsync();
        }

        await using var updateDb = GetDatabase().CreateDbContext();

        var rowVersion = await GetCertificateRowVersionAsync(
            updateDb, certificateId);

        await CreateService(updateDb).UpdateAsync(
            ownerId,
            certificateId,
            CreateUpdateRequest(rowVersion, "NEW-CERT-002"));

        await using var verifyDb = GetDatabase().CreateDbContext();

        var updated = await verifyDb.VehicleCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.IsNotNull(updated.CertificateNumberCiphertext);
        Assert.IsNotNull(updated.CertificateNumberHash);

        CollectionAssert.AreNotEqual(
            originalCiphertext,
            updated.CertificateNumberCiphertext);

        CollectionAssert.AreNotEqual(
            originalHash,
            updated.CertificateNumberHash);

        Assert.AreEqual(32, updated.CertificateNumberHash.Length);
    }

    /// <summary>
    /// 清空证件号码
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenCertificateNumberIsNull_ShouldClearCiphertextAndHash()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext, ownerId, vehicleId);

        await using (var setupDb = GetDatabase().CreateDbContext())
        {
            var certificate = await setupDb.VehicleCertificates
                .SingleAsync(x => x.Id == certificateId);

            certificate.CertificateNumberCiphertext = new byte[] { 1, 2, 3 };
            certificate.CertificateNumberHash = new byte[32];

            await setupDb.SaveChangesAsync();
        }

        await using var updateDb = GetDatabase().CreateDbContext();

        var rowVersion = await GetCertificateRowVersionAsync(
            updateDb, certificateId);

        await CreateService(updateDb).UpdateAsync(
            ownerId,
            certificateId,
            CreateUpdateRequest(rowVersion, certificateNumber: null));

        await using var verifyDb = GetDatabase().CreateDbContext();

        var updated = await verifyDb.VehicleCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.IsNull(updated.CertificateNumberCiphertext);
        Assert.IsNull(updated.CertificateNumberHash);
    }

    /// <summary>
    /// 修改证件附件
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenNewFileIsValid_ShouldUpdateFileId()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext, ownerId, vehicleId);

        var newFileId = await CreateFileAsync(
            GetDatabase().DbContext, ownerId);

        var rowVersion = await GetCertificateRowVersionAsync(
            GetDatabase().DbContext, certificateId);

        await CreateService(GetDatabase().DbContext).UpdateAsync(
            ownerId,
            certificateId,
            CreateUpdateRequest(rowVersion, fileId: newFileId));

        await using var verifyDb = GetDatabase().CreateDbContext();

        var certificate = await verifyDb.VehicleCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(newFileId, certificate.FileId);
    }

    /// <summary>
    /// 使用其他用户上传的附件
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenFileUploadedByOtherUser_ShouldThrowInvalidOperationException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var otherUserId = await CreateUserAsync(GetDatabase().DbContext);

        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext, ownerId, vehicleId);

        var otherFileId = await CreateFileAsync(
            GetDatabase().DbContext, otherUserId);

        var rowVersion = await GetCertificateRowVersionAsync(
            GetDatabase().DbContext, certificateId);

        var request = CreateUpdateRequest(
            rowVersion, fileId: otherFileId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => CreateService(GetDatabase().DbContext).UpdateAsync(
                ownerId, certificateId, request));
    }

    /// <summary>
    /// 使用已删除附件
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenFileDeleted_ShouldThrowInvalidOperationException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext, ownerId, vehicleId);

        var deletedFileId = await CreateFileAsync(
            GetDatabase().DbContext, ownerId, fileStatus: FileStatus.Deleted);

        var rowVersion = await GetCertificateRowVersionAsync(
            GetDatabase().DbContext, certificateId);

        var request = CreateUpdateRequest(
            rowVersion, fileId: deletedFileId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => CreateService(GetDatabase().DbContext).UpdateAsync(
                ownerId, certificateId, request));
    }

    /// <summary>
    /// 其他用户修改证件
    /// </summary>
    /// <returns></returns>

    [TestMethod]
    public async Task UpdateAsync_WhenOtherUserUpdatesCertificate_ShouldThrowKeyNotFoundException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var otherUserId = await CreateUserAsync(GetDatabase().DbContext);

        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext, ownerId, vehicleId);

        var rowVersion = await GetCertificateRowVersionAsync(
            GetDatabase().DbContext, certificateId);

        var request = CreateUpdateRequest(rowVersion);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => CreateService(GetDatabase().DbContext).UpdateAsync(
                otherUserId, certificateId, request));
    }
    /// <summary>
    /// 修改不存在的证件
    /// </summary>
    /// <returns></returns>

    [TestMethod]
    public async Task UpdateAsync_WhenCertificateDoesNotExist_ShouldThrowKeyNotFoundException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);

        var request = CreateUpdateRequest(new byte[8]);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => CreateService(GetDatabase().DbContext).UpdateAsync(
                ownerId,
                long.MaxValue,
                request));
    }


    /// <summary>
    /// 禁用用户修改证件
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenUserDisabled_ShouldThrowInvalidOperationException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext, ownerId, vehicleId);

        await using (var updateUserDb = GetDatabase().CreateDbContext())
        {
            var user = await updateUserDb.Users
                .SingleAsync(x => x.Id == ownerId);

            user.UserStatus = UserStatus.Disabled;

            await updateUserDb.SaveChangesAsync();
        }

        var rowVersion = await GetCertificateRowVersionAsync(
            GetDatabase().DbContext, certificateId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => CreateService(GetDatabase().DbContext).UpdateAsync(
                ownerId,
                certificateId,
                CreateUpdateRequest(rowVersion)));
    }

    /// <summary>
    /// 禁用车辆修改证件
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenVehicleDisabled_ShouldThrowInvalidOperationException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext, ownerId, vehicleId);

        await using (var updateVehicleDb = GetDatabase().CreateDbContext())
        {
            var vehicle = await updateVehicleDb.Vehicles
                .SingleAsync(x => x.Id == vehicleId);

            vehicle.VehicleStatus = VehicleStatus.Disabled;

            await updateVehicleDb.SaveChangesAsync();
        }

        await using var updateDb = GetDatabase().CreateDbContext();
        var rowVersion = await GetCertificateRowVersionAsync(
            updateDb, certificateId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => CreateService(updateDb).UpdateAsync(
                ownerId,
                certificateId,
                CreateUpdateRequest(rowVersion)));
    }

    /// <summary>
    /// 待审核证件不允许修改
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenCertificatePending_ShouldThrowInvalidOperationException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext,
            ownerId,
            vehicleId,
            certificateStatus: 2);

        var rowVersion = await GetCertificateRowVersionAsync(
            GetDatabase().DbContext, certificateId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => CreateService(GetDatabase().DbContext).UpdateAsync(
                ownerId,
                certificateId,
                CreateUpdateRequest(rowVersion)));
    }

    /// <summary>
    /// 审核通过证件不允许修改
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenCertificateApproved_ShouldThrowInvalidOperationException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext,
            ownerId,
            vehicleId,
            certificateStatus: 3);

        var rowVersion = await GetCertificateRowVersionAsync(
            GetDatabase().DbContext, certificateId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => CreateService(GetDatabase().DbContext).UpdateAsync(
                ownerId,
                certificateId,
                CreateUpdateRequest(rowVersion)));
    }


    /// <summary>
    /// 历史版本证件不允许修改
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenCertificateIsHistoricalVersion_ShouldThrowInvalidOperationException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext,
            ownerId,
            vehicleId,
            certificateStatus: 1,
            isCurrent: false);

        var rowVersion = await GetCertificateRowVersionAsync(
            GetDatabase().DbContext, certificateId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => CreateService(GetDatabase().DbContext).UpdateAsync(
                ownerId,
                certificateId,
                CreateUpdateRequest(rowVersion)));
    }


    /// <summary>
    /// 到期日期早于签发日期
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenExpiryDateEarlierThanIssueDate_ShouldThrowArgumentException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext, ownerId, vehicleId);

        var rowVersion = await GetCertificateRowVersionAsync(
            GetDatabase().DbContext, certificateId);

        var request = CreateUpdateRequest(
            rowVersion,
            issueDate: new DateOnly(2028, 1, 1),
            expiryDate: new DateOnly(2027, 1, 1));

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => CreateService(GetDatabase().DbContext).UpdateAsync(
                ownerId, certificateId, request));
    }

    /// <summary>
    /// 使用旧 RowVersion 修改证件
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenRowVersionIsStale_ShouldThrowDbUpdateConcurrencyException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext, ownerId, vehicleId);

        // 请求 A 读取旧版本。
        byte[] oldRowVersion;

        await using (var contextA = GetDatabase().CreateDbContext())
        {
            oldRowVersion = await GetCertificateRowVersionAsync(
                contextA, certificateId);
        }

        // 请求 B 先完成修改。
        await using (var contextB = GetDatabase().CreateDbContext())
        {
            var certificate = await contextB.VehicleCertificates
                .SingleAsync(x => x.Id == certificateId);

            certificate.AuditRemark = "并发修改测试";

            await contextB.SaveChangesAsync();
        }

        // 请求 A 使用旧 RowVersion 再次修改。
        await using var contextAUpdate = GetDatabase().CreateDbContext();

        var request = CreateUpdateRequest(
            oldRowVersion,
            certificateNumber: "STALE-ROWVERSION");

        await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(
            () => CreateService(contextAUpdate).UpdateAsync(
                ownerId, certificateId, request));
    }

    /// <summary>
    /// 已过期证件不允许修改
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenCertificateExpired_ShouldThrowInvalidOperationException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);
        var vehicleId = await CreateVehicleAsync(
            GetDatabase().DbContext, ownerId);

        var certificateId = await CreateCertificateAsync(
            GetDatabase().DbContext,
            ownerId,
            vehicleId,
            certificateStatus: 5);

        var rowVersion = await GetCertificateRowVersionAsync(
            GetDatabase().DbContext, certificateId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => CreateService(GetDatabase().DbContext).UpdateAsync(
                ownerId,
                certificateId,
                CreateUpdateRequest(rowVersion)));
    }

    /// <summary>
    /// RowVersion 长度不正确
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task UpdateAsync_WhenRowVersionLengthIsInvalid_ShouldThrowArgumentException()
    {
        var ownerId = await CreateUserAsync(GetDatabase().DbContext);

        var request = CreateUpdateRequest(
            new byte[] { 1, 2, 3 });

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => CreateService(GetDatabase().DbContext).UpdateAsync(
                ownerId,
                1,
                request));
    }


    // =========================================================
    // 创建证件新版本
    // =========================================================

    /// <summary>
    /// 审核通过后创建新版本
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenCertificateApproved_ShouldCreateNewVersion()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Approved);

        var service = CreateService(db);

        var newId = await service.CreateNewVersionAsync(
            ownerUserId,
            originalId,
            CreateRequest());

        Assert.AreNotEqual(originalId, newId);

        var original = await db.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == originalId);

        var current = await db.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == newId);

        Assert.IsFalse(original.IsCurrent);
        Assert.IsTrue(current.IsCurrent);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.NotSubmitted,
            current.CertificateStatus);
    }

    /// <summary>
    /// 已过期证件创建新版本
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenCertificateExpired_ShouldCreateNewVersion()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Expired);

        var service = CreateService(db);

        var newId = await service.CreateNewVersionAsync(
            ownerUserId,
            originalId,
            CreateRequest());

        var current = await db.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == newId);

        Assert.IsTrue(current.IsCurrent);
        Assert.AreEqual(
            (byte)VehicleCertificateStatus.NotSubmitted,
            current.CertificateStatus);
    }

    /// <summary>
    /// 待审核证件创建新版本
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenCertificatePending_ShouldCreateNewVersion()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Pending);

        var service = CreateService(db);

        var newId = await service.CreateNewVersionAsync(
            ownerUserId,
            originalId,
            CreateRequest());

        var current = await db.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == newId);

        Assert.IsTrue(current.IsCurrent);
        Assert.AreEqual(
            (byte)VehicleCertificateStatus.NotSubmitted,
            current.CertificateStatus);
    }

    /// <summary>
    /// 历史版本不能创建新版本
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenOriginalVersionIsHistorical_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Approved,
            isCurrent: false);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateNewVersionAsync(
                ownerUserId,
                originalId,
                CreateRequest()));
    }

    /// <summary>
    /// 不允许跨用户操作
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenCertificateBelongsToOtherUser_ShouldThrowKeyNotFoundException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var otherUserId = await CreateUserAsync(db);

        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Approved);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => service.CreateNewVersionAsync(
                otherUserId,
                originalId,
                CreateRequest()));
    }

    /// <summary>
    /// 禁用车辆不能创建新版本
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenVehicleDisabled_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Approved);

        var vehicle = await db.Vehicles
            .SingleAsync(x => x.Id == vehicleId);

        vehicle.VehicleStatus = VehicleStatus.Disabled;

        await db.SaveChangesAsync();

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateNewVersionAsync(
                ownerUserId,
                originalId,
                CreateRequest()));
    }

    /// <summary>
    /// 不允许改变证件类型
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenCertificateTypeChanged_ShouldThrowArgumentException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Approved);

        var service = CreateService(db);

        var request = new CreateVehicleCertificateRequest
        {
            CertificateType = VehicleCertificateType.MotorVehicleRegistrationCertificate,
            CertificateNumber = "NEW-CERT-001"
        };

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.CreateNewVersionAsync(
                ownerUserId,
                originalId,
                request));
    }

    /// <summary>
    /// 不允许关联他人附件
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenFileBelongsToOtherUser_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var otherUserId = await CreateUserAsync(db);

        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Approved);

        var fileId = await CreateFileAsync(db, otherUserId);

        var service = CreateService(db);

        var request = new CreateVehicleCertificateRequest
        {
            CertificateType = VehicleCertificateType.VehicleLicense,
            CertificateNumber = "NEW-CERT-002",
            FileId = fileId
        };

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateNewVersionAsync(
                ownerUserId,
                originalId,
                request));
    }

    /// <summary>
    /// 不允许关联已删除附件
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenFileIsDeleted_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Approved);

        var deletedFileId = await CreateFileAsync(
            db,
            ownerUserId,
            fileStatus: FileStatus.Deleted);

        var service = CreateService(db);

        var request = new CreateVehicleCertificateRequest
        {
            CertificateType = VehicleCertificateType.VehicleLicense,
            CertificateNumber = "NEW-CERT-003",
            FileId = deletedFileId
        };

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateNewVersionAsync(
                ownerUserId,
                originalId,
                request));
    }

    /// <summary>
    /// 原版本保留且变为历史版本
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenVersionCreated_ShouldPreserveOriginalCertificate()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Approved);

        var originalBefore = await db.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == originalId);

        var service = CreateService(db);

        var newId = await service.CreateNewVersionAsync(
            ownerUserId,
            originalId,
            CreateRequest());

        var originalAfter = await db.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == originalId);

        Assert.AreEqual(
            originalBefore.CertificateNo,
            originalAfter.CertificateNo);

        Assert.AreEqual(
            originalBefore.VehicleId,
            originalAfter.VehicleId);

        Assert.AreEqual(
            originalBefore.CertificateType,
            originalAfter.CertificateType);

        Assert.AreEqual(
            originalBefore.CertificateStatus,
            originalAfter.CertificateStatus);

        Assert.IsFalse(originalAfter.IsCurrent);

        Assert.IsTrue(
            await db.VehicleCertificates.AnyAsync(x => x.Id == newId));
    }

    /// <summary>
    /// 新版本审核信息为空
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenVersionCreated_ShouldResetAuditInformation()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var auditorUserId = await CreateUserAsync(db);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Approved);

        var original = await db.VehicleCertificates
            .SingleAsync(x => x.Id == originalId);

        original.AuditedByUserId = auditorUserId;
        original.AuditedAt = DateTime.UtcNow;
        original.AuditRemark = "原版本审核通过";

        await db.SaveChangesAsync();

        var service = CreateService(db);

        var newId = await service.CreateNewVersionAsync(
            ownerUserId,
            originalId,
            CreateRequest());

        var current = await db.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == newId);

        Assert.IsNull(current.AuditedByUserId);
        Assert.IsNull(current.AuditedAt);
        Assert.IsNull(current.AuditRemark);
    }

    /// <summary>
    /// 新版本业务编号不同
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CreateNewVersionAsync_WhenVersionCreated_ShouldGenerateNewCertificateNo()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var originalId = await CreateCertificateAsync(
            db,
            ownerUserId,
            vehicleId,
            certificateStatus: (byte)VehicleCertificateStatus.Approved);

        var originalNo = await db.VehicleCertificates
            .Where(x => x.Id == originalId)
            .Select(x => x.CertificateNo)
            .SingleAsync();

        var service = CreateService(db);

        var newId = await service.CreateNewVersionAsync(
            ownerUserId,
            originalId,
            CreateRequest());

        var newNo = await db.VehicleCertificates
            .Where(x => x.Id == newId)
            .Select(x => x.CertificateNo)
            .SingleAsync();

        Assert.AreNotEqual(originalNo, newNo);
        Assert.IsFalse(string.IsNullOrWhiteSpace(newNo));
    }

    // =========================================================
    // 车辆证件查询
    // =========================================================

    /// <summary>
    /// 查询证件详情成功
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task GetByIdAsync_WhenCertificateBelongsToOwner_ShouldReturnDto()
    {
        await using var db = CreateDbContext();

        var ownerId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerId);

        var certificateId = await CreateCertificateAsync(
            db, ownerId, vehicleId);

        var certificate = await db.VehicleCertificates
            .SingleAsync(x => x.Id == certificateId);

        certificate.CertificateNumberCiphertext = new byte[] { 1, 2, 3 };
        certificate.CertificateNumberHash = new byte[32];

        await db.SaveChangesAsync();

        var result = await CreateService(db).GetByIdAsync(
            ownerId, certificateId);

        Assert.IsNotNull(result);
        Assert.AreEqual(certificateId, result.Id);
        Assert.AreEqual(vehicleId, result.VehicleId);
        Assert.AreEqual(
            VehicleCertificateType.VehicleLicense,
            result.CertificateType);

        Assert.IsTrue(result.HasCertificateNumber);
        Assert.IsTrue(result.IsCurrent);

        Assert.AreEqual(
            VehicleCertificateStatus.NotSubmitted,
            result.CertificateStatus);

        Assert.IsNotNull(result.RowVersion);
        Assert.AreEqual(8, result.RowVersion.Length);
    }

    /// <summary>
    /// 查询不存在的证件
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task GetByIdAsync_WhenCertificateDoesNotExist_ShouldReturnNull()
    {
        await using var db = CreateDbContext();

        var ownerId = await CreateUserAsync(db);

        var result = await CreateService(db).GetByIdAsync(
            ownerId, 999999);

        Assert.IsNull(result);
    }


    /// <summary>
    /// 其他用户不能查询证件
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task GetByIdAsync_WhenCertificateBelongsToOtherUser_ShouldReturnNull()
    {
        await using var db = CreateDbContext();

        var ownerId = await CreateUserAsync(db);
        var otherUserId = await CreateUserAsync(db);

        var vehicleId = await CreateVehicleAsync(db, ownerId);

        var certificateId = await CreateCertificateAsync(
            db, ownerId, vehicleId);

        var result = await CreateService(db).GetByIdAsync(
            otherUserId, certificateId);

        Assert.IsNull(result);
    }

    /// <summary>
    /// 查询车辆全部证件版本
    /// </summary>
    /// <returns></returns>

    [TestMethod]
    public async Task GetByVehicleAsync_ShouldReturnCurrentAndHistoricalVersions()
    {
        await using var db = CreateDbContext();

        var ownerId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerId);

        var historicalId = await CreateCertificateAsync(
            db,
            ownerId,
            vehicleId,
            certificateStatus: 3,
            isCurrent: false);

        var currentId = await CreateCertificateAsync(
            db,
            ownerId,
            vehicleId,
            certificateStatus: 1,
            isCurrent: true);

        var historical = await db.VehicleCertificates
            .SingleAsync(x => x.Id == historicalId);

        var current = await db.VehicleCertificates
            .SingleAsync(x => x.Id == currentId);

        historical.CreatedAt = new DateTime(
            2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        current.CreatedAt = new DateTime(
            2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);

        await db.SaveChangesAsync();

        var result = await CreateService(db).GetByVehicleAsync(
            ownerId, vehicleId);

        Assert.IsNotNull(result);
        Assert.AreEqual(vehicleId, result.VehicleId);
        Assert.AreEqual(2, result.Items.Count);

        Assert.AreEqual(currentId, result.Items[0].Id);
        Assert.IsTrue(result.Items[0].IsCurrent);

        Assert.AreEqual(historicalId, result.Items[1].Id);
        Assert.IsFalse(result.Items[1].IsCurrent);
    }

    /// <summary>
    /// 其他用户不能查询车辆证件列表
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task GetByVehicleAsync_WhenVehicleBelongsToOtherUser_ShouldReturnNull()
    {
        await using var db = CreateDbContext();

        var ownerId = await CreateUserAsync(db);
        var otherUserId = await CreateUserAsync(db);

        var vehicleId = await CreateVehicleAsync(db, ownerId);

        await CreateCertificateAsync(
            db, ownerId, vehicleId);

        var result = await CreateService(db).GetByVehicleAsync(
            otherUserId, vehicleId);

        Assert.IsNull(result);
    }

    /// <summary>
    /// 查询不存在的车辆
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task GetByVehicleAsync_WhenVehicleDoesNotExist_ShouldReturnNull()
    {
        await using var db = CreateDbContext();

        var ownerId = await CreateUserAsync(db);

        var result = await CreateService(db).GetByVehicleAsync(
            ownerId, 999999);

        Assert.IsNull(result);
    }


    /// <summary>
    /// 测试完整证件生命周期
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task CertificateLifecycle_CreateUpdateCreateNewVersionAndQuery_ShouldRemainConsistent()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var auditorUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var service = CreateService(db);

        // 1. 创建证件。
        var originalId = await service.CreateAsync(
            ownerUserId,
            vehicleId,
            CreateRequest());

        Assert.IsTrue(originalId > 0);

        // 2. 修改证件。
        var rowVersion = await GetCertificateRowVersionAsync(
            db, originalId);

        await service.UpdateAsync(
            ownerUserId,
            originalId,
            CreateUpdateRequest(
                rowVersion,
                certificateNumber: "UPDATED-CERTIFICATE"));

        // 3. 查询修改后的证件。
        var updated = await service.GetByIdAsync(
            ownerUserId, originalId);

        Assert.IsNotNull(updated);
        Assert.AreEqual(originalId, updated.Id);
        Assert.IsTrue(updated.HasCertificateNumber);
        Assert.IsTrue(updated.IsCurrent);

        Assert.AreEqual(
            VehicleCertificateStatus.NotSubmitted,
            updated.CertificateStatus);

        // 4. 模拟证件审核通过。
        var original = await db.VehicleCertificates
            .SingleAsync(x => x.Id == originalId);

        original.CertificateStatus =
            (byte)VehicleCertificateStatus.Approved;

        original.AuditedByUserId = auditorUserId;
        original.AuditedAt = DateTime.UtcNow;
        original.AuditRemark = "审核通过";

        await db.SaveChangesAsync();

        // 5. 创建证件新版本。
        var newId = await service.CreateNewVersionAsync(
            ownerUserId,
            originalId,
            CreateRequest());

        Assert.IsTrue(newId > 0);
        Assert.AreNotEqual(originalId, newId);

        // 6. 查询车辆全部证件版本。
        var result = await service.GetByVehicleAsync(
            ownerUserId, vehicleId);

        Assert.IsNotNull(result);
        Assert.AreEqual(vehicleId, result.VehicleId);
        Assert.AreEqual(2, result.Items.Count);

        // 7. 验证原版本。
        var historical = result.Items.Single(
            x => x.Id == originalId);

        Assert.IsFalse(historical.IsCurrent);

        Assert.AreEqual(
            VehicleCertificateStatus.Approved,
            historical.CertificateStatus);

        // 8. 验证新版本。
        var current = result.Items.Single(
            x => x.Id == newId);

        Assert.IsTrue(current.IsCurrent);

        Assert.AreEqual(
            VehicleCertificateStatus.NotSubmitted,
            current.CertificateStatus);

        Assert.IsNull(current.AuditedByUserId);
        Assert.IsNull(current.AuditedAt);
        Assert.IsNull(current.AuditRemark);
    }

    /// <summary>
    /// 测试车辆没有证件时返回空列表
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task GetByVehicleAsync_WhenVehicleHasNoCertificates_ShouldReturnEmptyList()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var vehicleId = await CreateVehicleAsync(db, ownerUserId);

        var result = await CreateService(db).GetByVehicleAsync(
            ownerUserId, vehicleId);

        Assert.IsNotNull(result);
        Assert.AreEqual(vehicleId, result.VehicleId);
        Assert.AreEqual(0, result.Items.Count);
    }



    // =========================================================
    // 测试辅助方法
    // =========================================================

    private static CityRelayDbContext CreateDbContext()
    {
        return GetDatabase().CreateDbContext();
    }

    private static VehicleCertificateService CreateService(
        CityRelayDbContext dbContext)
    {
        return new VehicleCertificateService(
            dbContext,
            CreateCryptoService(),
            RbacTestHelper.CreateAuditWriter(dbContext),
            new SystemConfigurationReader(dbContext));
    }

    private static SecurityCryptoService CreateCryptoService()
    {
        return new SecurityCryptoService(
            Options.Create(new SecurityOptions()));
    }

    private static CreateVehicleCertificateRequest CreateRequest()
    {
        return new CreateVehicleCertificateRequest
        {
            CertificateType =
                VehicleCertificateType.VehicleLicense,
            CertificateNumber = "粤B123456"
        };
    }

    private static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        UserStatus userStatus = UserStatus.Normal)
    {
        var now = DateTime.UtcNow;

        var user = new User
        {
            UserNo = Guid.NewGuid().ToString("N"),
            Nickname = "车辆证件测试用户",
            UserStatus = userStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Users.Add(user);

        await dbContext.SaveChangesAsync();

        return user.Id;
    }


    private static async Task<long> CreateVehicleAsync(
        CityRelayDbContext dbContext,
        long ownerUserId)
    {
        var now = DateTime.UtcNow;
        var unique = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();

        var vehicle = new Vehicle
        {
            VehicleNo = Guid.NewGuid().ToString("N"),
            OwnerUserId = ownerUserId,
            PlateNumber = $"测{unique}",
            PlateNumberNormalized = $"测{unique}",
            VehicleType = VehicleType.Flatbed,
            VehicleStatus = VehicleStatus.Normal,
            AuditStatus = VehicleAuditStatus.NotSubmitted,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Vehicles.Add(vehicle);

        await dbContext.SaveChangesAsync();

        return vehicle.Id;
    }


    private static async Task<long> CreateFileAsync(
    CityRelayDbContext dbContext,
    long uploadedByUserId,
    FileStatus fileStatus = FileStatus.Active)
    {
        var now = DateTime.UtcNow;

        var file = new FileRecord
        {
            FileNo = Guid.NewGuid().ToString("N"),
            OriginalFileName = "certificate.jpg",
            StoredFileName = $"{Guid.NewGuid():N}.jpg",

            StorageProvider = FileStorageProvider.LocalFileSystem,
            StorageContainer = "test",
            StoragePath = $"certificates/{Guid.NewGuid():N}.jpg",

            FileExtension = ".jpg",
            ContentType = "image/jpeg",
            FileSize = 1024,
            FileHash = RandomNumberGenerator.GetBytes(32),

            FileCategory = FileCategory.UserAvatar,
            FileStatus = fileStatus,

            UploadedByUserId = uploadedByUserId,
            UploadedAt = now,

            // 必须遵守 CK_FileRecords_DeletedAt 约束
            DeletedAt = fileStatus == FileStatus.Deleted ? now : null,

            CreatedAt = now
        };

        dbContext.FileRecords.Add(file);

        await dbContext.SaveChangesAsync();

        return file.Id;
    }

    private static SqlServerTestDatabase GetDatabase()
    {
        if (_database is null)
        {
            Assert.Inconclusive(
                "未启用 SQL Server 集成测试。" +
                "请配置 CITYRELAY_TEST_SQLSERVER，" +
                "并设置 CITYRELAY_ALLOW_TEST_DATABASE_CREATION=1。");
        }

        return _database!;
    }
    private static async Task<long> CreateCertificateAsync(
    CityRelayDbContext dbContext,
    long ownerUserId,
    long vehicleId,
    byte certificateStatus = 1,
    bool isCurrent = true,
    long? fileId = null)
    {
        var now = DateTime.UtcNow;

        var certificate = new VehicleCertificate
        {
            CertificateNo = Guid.NewGuid().ToString("N"),
            VehicleId = vehicleId,
            CertificateType = (byte)VehicleCertificateType.VehicleLicense,
            CertificateNumberCiphertext = null,
            CertificateNumberHash = null,
            FileId = fileId,
            IssueDate = new DateOnly(2026, 1, 1),
            ExpiryDate = new DateOnly(2028, 1, 1),
            IsCurrent = isCurrent,
            CertificateStatus = certificateStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.VehicleCertificates.Add(certificate);

        await dbContext.SaveChangesAsync();

        return certificate.Id;
    }

    private static UpdateVehicleCertificateRequest CreateUpdateRequest(
    byte[] rowVersion,
    string? certificateNumber = "TEST-CERT-UPDATED",
    long? fileId = null,
    DateOnly? issueDate = null,
    DateOnly? expiryDate = null)
    {
        return new UpdateVehicleCertificateRequest
        {
            CertificateNumber = certificateNumber,
            FileId = fileId,
            IssueDate = issueDate ?? new DateOnly(2026, 2, 1),
            ExpiryDate = expiryDate ?? new DateOnly(2028, 2, 1),
            RowVersion = rowVersion
        };
    }

    private static async Task<byte[]> GetCertificateRowVersionAsync(
    CityRelayDbContext dbContext,
    long certificateId)
    {
        var certificate = await dbContext.VehicleCertificates
            .AsNoTracking()
            .Where(x => x.Id == certificateId)
            .Select(x => new { x.RowVersion })
            .SingleAsync();

        return certificate.RowVersion;
    }


}
