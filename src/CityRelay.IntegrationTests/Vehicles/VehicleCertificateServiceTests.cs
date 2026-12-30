
using CityRelay.Application.Vehicles.Models;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Vehicles;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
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
            userStatus: 2);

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

        vehicle.VehicleStatus = (byte)VehicleStatus.Disabled;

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
            fileStatus: 2,
            deletedAt: DateTime.UtcNow);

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
            CreateCryptoService());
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
        byte userStatus = 1)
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
            VehicleStatus = (byte)VehicleStatus.Normal,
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
        byte fileStatus = 1,
        DateTime? deletedAt = null)
    {
        var now = DateTime.UtcNow;
        var id = Guid.NewGuid().ToString("N");

        var file = new FileRecord
        {
            FileNo = id,
            OriginalFileName = "vehicle-license.jpg",
            StoredFileName = $"{id}.jpg",
            StorageProvider = 1,
            StorageContainer = "cityrelay-test",
            StoragePath = $"vehicle-certificates/{id}.jpg",
            FileExtension = ".jpg",
            ContentType = "image/jpeg",
            FileSize = 1024,
            FileCategory = 1,
            FileStatus = fileStatus,
            UploadedByUserId = uploadedByUserId,
            UploadedAt = now,
            CreatedAt = now,
            DeletedAt = deletedAt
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
}
