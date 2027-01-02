using CityRelay.Application.Drivers.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Domain.Rules;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Configs;
using CityRelay.Infrastructure.Services.Drivers;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Security.Cryptography;

namespace CityRelay.IntegrationTests.Drivers;

/// <summary>
/// 司机证件管理服务集成测试（DB04）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class DriverCertificateServiceTests
{
    private static DriverCertificateService CreateService(
        CityRelayDbContext dbContext)
    {
        return new DriverCertificateService(
            dbContext,
            new SecurityCryptoService(
                Options.Create(new SecurityOptions())),
            RbacTestHelper.CreateAuditWriter(dbContext),
            new SystemConfigurationReader(dbContext));
    }

    /// <summary>
    /// 播种司机证件人工审核开关键（true=按人工审核流程）。
    /// </summary>
    private static async Task SeedManualAuditAsync(
        CityRelayDbContext dbContext,
        string configValue = "true",
        bool isEnabled = true)
    {
        var now = DateTime.UtcNow;

        dbContext.SystemConfigurations.Add(new SystemConfiguration
        {
            ConfigKey = SystemConfigurationReader.DriverCertificateManualAuditKey,
            ConfigValue = configValue,
            ConfigGroup = "AUDIT",
            ConfigDescription = "司机证件人工审核开关",
            IsEnabled = isEnabled,
            CreatedAt = now,
            UpdatedAt = now
        });

        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();
    }

    private static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname = "司机证件测试用户")
    {
        var now = DateTime.UtcNow;

        var user = new User
        {
            UserNo = Guid.NewGuid().ToString("N"),
            Nickname = nickname,
            UserStatus = UserStatus.Normal,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        return user.Id;
    }

    private static async Task<long> CreateDriverAsync(
        CityRelayDbContext dbContext,
        long userId)
    {
        var now = DateTime.UtcNow;

        var driver = new Domain.Entities.Drivers.Driver
        {
            DriverNo = Guid.NewGuid().ToString("N"),
            UserId = userId,
            DriverName = "张三",
            DriverStatus = DriverStatus.Normal,
            AuditStatus = DriverAuditStatus.NotSubmitted,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Drivers.Add(driver);
        await dbContext.SaveChangesAsync();

        return driver.Id;
    }

    private static async Task<byte[]> GetCertificateRowVersionAsync(
        CityRelayDbContext dbContext,
        long certificateId)
    {
        return await dbContext.DriverCertificates
            .AsNoTracking()
            .Where(x => x.Id == certificateId)
            .Select(x => x.RowVersion)
            .SingleAsync();
    }

    [TestMethod]
    public async Task Create_ShouldStoreCiphertextAndHashWithoutPlaintext()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        const string plainNumber = "110101199001011234";

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard,
                CertificateNumber = plainNumber,
                IssueDate = new DateOnly(2020, 1, 1),
                ExpiryDate = new DateOnly(2030, 1, 1)
            });

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            DriverCertificateType.IdentityCard,
            certificate.CertificateType);
        Assert.AreEqual(
            DriverCertificateStatus.NotSubmitted,
            certificate.CertificateStatus);
        Assert.IsTrue(certificate.IsCurrent);
        Assert.IsNotNull(certificate.CertificateNumberCiphertext);
        Assert.IsNotNull(certificate.CertificateNumberHash);

        // 明文不得出现在数据库中。
        var stored = await dbContext.DriverCertificates
            .AsNoTracking()
            .Where(x => x.Id == certificateId)
            .Select(x => x.CertificateNumberCiphertext)
            .SingleAsync();

        var raw = stored ?? Array.Empty<byte>();
        var rawText = System.Text.Encoding.UTF8.GetString(raw);

        Assert.IsFalse(rawText.Contains(plainNumber));

        // 查询接口仅回显脱敏号码，不返回明文。
        var list = await service.GetByDriverAsync(userId, driverId);
        Assert.IsNotNull(list);
        var dto = list.Items.Single(x => x.Id == certificateId);
        Assert.IsTrue(dto.HasCertificateNumber);
        Assert.AreEqual("110101********1234", dto.MaskedCertificateNumber);
        Assert.IsFalse(dto.MaskedCertificateNumber!.Contains(plainNumber));
    }

    [TestMethod]
    public async Task Create_WhenCurrentVersionExists_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard,
                CertificateNumber = "110101199001011234"
            });

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.CreateAsync(
                userId,
                driverId,
                new CreateDriverCertificateRequest
                {
                    CertificateType = DriverCertificateType.IdentityCard,
                    CertificateNumber = "110101199001019999"
                }));
    }

    [TestMethod]
    public async Task Create_ByNonOwner_ShouldThrowKeyNotFoundException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var otherUserId = await CreateUserAsync(dbContext, "他人");
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(() =>
            service.CreateAsync(
                otherUserId,
                driverId,
                new CreateDriverCertificateRequest
                {
                    CertificateType = DriverCertificateType.IdentityCard
                }));
    }

    [TestMethod]
    public async Task Create_WithExpiryBeforeIssue_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.CreateAsync(
                userId,
                driverId,
                new CreateDriverCertificateRequest
                {
                    CertificateType = DriverCertificateType.IdentityCard,
                    IssueDate = new DateOnly(2025, 1, 1),
                    ExpiryDate = new DateOnly(2024, 1, 1)
                }));
    }

    [TestMethod]
    public async Task Update_WhenRejected_ShouldResetStatusToNotSubmitted()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard,
                CertificateNumber = "110101199001011234"
            });

        dbContext.ChangeTracker.Clear();

        // 直接置为拒绝状态以模拟审核拒绝后的证件。
        var certificate = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        certificate.CertificateStatus = DriverCertificateStatus.Rejected;
        certificate.AuditRemark = "照片不清晰";

        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        await service.UpdateAsync(
            userId,
            certificateId,
            new UpdateDriverCertificateRequest
            {
                CertificateNumber = "110101199001015555",
                RowVersion = await GetCertificateRowVersionAsync(
                    dbContext,
                    certificateId)
            });

        dbContext.ChangeTracker.Clear();

        var updated = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            DriverCertificateStatus.NotSubmitted,
            updated.CertificateStatus);
        Assert.IsNull(updated.AuditRemark);
    }

    [TestMethod]
    public async Task Update_WhenApproved_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard
            });

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        certificate.CertificateStatus = DriverCertificateStatus.Approved;

        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetCertificateRowVersionAsync(
            dbContext,
            certificateId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.UpdateAsync(
                userId,
                certificateId,
                new UpdateDriverCertificateRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task CreateNewVersion_ShouldKeepOldVersionAsHistory()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard,
                CertificateNumber = "110101199001011234"
            });

        dbContext.ChangeTracker.Clear();

        // 置为审核通过，使其只能通过换发变更。
        var certificate = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        certificate.CertificateStatus = DriverCertificateStatus.Approved;

        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        var newCertificateId = await service.CreateNewVersionAsync(
            userId,
            certificateId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard,
                CertificateNumber = "110101199001019999"
            });

        dbContext.ChangeTracker.Clear();

        var all = await dbContext.DriverCertificates
            .Where(x => x.DriverId == driverId)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, all.Count);

        // 旧版本保留且不再是当前版本，审核结果不被改写。
        Assert.IsFalse(all[0].IsCurrent);
        Assert.AreEqual(
            DriverCertificateStatus.Approved,
            all[0].CertificateStatus);

        // 新版本成为当前版本并回到未提交。
        Assert.AreEqual(newCertificateId, all[1].Id);
        Assert.IsTrue(all[1].IsCurrent);
        Assert.AreEqual(
            DriverCertificateStatus.NotSubmitted,
            all[1].CertificateStatus);
    }

    [TestMethod]
    public async Task CreateNewVersion_WithDifferentType_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard
            });

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        certificate.CertificateStatus = DriverCertificateStatus.Approved;

        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.CreateNewVersionAsync(
                userId,
                certificateId,
                new CreateDriverCertificateRequest
                {
                    CertificateType = DriverCertificateType.DrivingLicense
                }));
    }

    [TestMethod]
    public async Task CertificateAudit_ShouldTransitionStatusAndRecordAuditor()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.DrivingLicense,
                CertificateNumber = "110101199001011234"
            });

        dbContext.ChangeTracker.Clear();

        await SeedManualAuditAsync(dbContext);

        // 提交审核。
        await service.SubmitAuditAsync(
            userId,
            certificateId,
            await GetCertificateRowVersionAsync(dbContext, certificateId));

        dbContext.ChangeTracker.Clear();

        var pending = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            DriverCertificateStatus.Pending,
            pending.CertificateStatus);

        // 审核通过。
        await service.ApproveAsync(
            auditorUserId,
            certificateId,
            new ReviewDriverCertificateRequest
            {
                RowVersion = await GetCertificateRowVersionAsync(
                    dbContext,
                    certificateId),
                AuditRemark = "证件有效"
            });

        dbContext.ChangeTracker.Clear();

        var approved = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            DriverCertificateStatus.Approved,
            approved.CertificateStatus);
        Assert.AreEqual(auditorUserId, approved.AuditedByUserId);
        Assert.IsNotNull(approved.AuditedAt);
    }

    [TestMethod]
    public async Task CertificateReject_WithoutRemark_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard
            });

        dbContext.ChangeTracker.Clear();

        await SeedManualAuditAsync(dbContext);

        await service.SubmitAuditAsync(
            userId,
            certificateId,
            await GetCertificateRowVersionAsync(dbContext, certificateId));

        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetCertificateRowVersionAsync(
            dbContext,
            certificateId);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.RejectAsync(
                auditorUserId,
                certificateId,
                new ReviewDriverCertificateRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task GetByDriver_ShouldReturnAllVersionsIncludingHistory()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var otherUserId = await CreateUserAsync(dbContext, "他人");
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard
            });

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        certificate.CertificateStatus = DriverCertificateStatus.Approved;

        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        await service.CreateNewVersionAsync(
            userId,
            certificateId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard
            });

        dbContext.ChangeTracker.Clear();

        var list = await service.GetByDriverAsync(userId, driverId);

        Assert.IsNotNull(list);
        Assert.AreEqual(2, list.Items.Count);

        Assert.IsNull(await service.GetByDriverAsync(otherUserId, driverId));
    }

    /// <summary>
    /// 已确认语义：证件正反面附件为选填，未提供附件时保存成功且附件字段为空。
    /// </summary>
    [TestMethod]
    public async Task Create_WithoutAttachments_ShouldSucceedAndKeepAttachmentsNull()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard
            });

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.IsNull(certificate.FrontFileId);
        Assert.IsNull(certificate.BackFileId);
    }

    /// <summary>
    /// 已确认语义：附件选填，但一旦提供就必须通过归属校验。
    /// </summary>
    [TestMethod]
    public async Task Create_WithAttachmentOwnedByOtherUser_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var otherUserId = await CreateUserAsync(dbContext, "他人");
        var driverId = await CreateDriverAsync(dbContext, userId);

        var fileId = await CreateFileAsync(dbContext, otherUserId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.CreateAsync(
                userId,
                driverId,
                new CreateDriverCertificateRequest
                {
                    CertificateType = DriverCertificateType.IdentityCard,
                    FrontFileId = fileId
                }));

        dbContext.ChangeTracker.Clear();

        Assert.AreEqual(
            0,
            await dbContext.DriverCertificates.CountAsync(
                x => x.DriverId == driverId));
    }

    /// <summary>
    /// 已确认语义：附件选填，但一旦提供就必须属于当前操作者且分类正确。
    /// </summary>
    [TestMethod]
    public async Task Create_WithOwnAttachment_ShouldSucceed()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var frontFileId = await CreateFileAsync(dbContext, userId);
        var backFileId = await CreateFileAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard,
                FrontFileId = frontFileId,
                BackFileId = backFileId
            });

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(frontFileId, certificate.FrontFileId);
        Assert.AreEqual(backFileId, certificate.BackFileId);
    }

    private static async Task<long> CreateFileAsync(
        CityRelayDbContext dbContext,
        long uploadedByUserId,
        FileCategory fileCategory = FileCategory.DriverCertificate,
        FileStatus fileStatus = FileStatus.Active)
    {
        var now = DateTime.UtcNow;

        var file = new FileRecord
        {
            FileNo = Guid.NewGuid().ToString("N"),
            OriginalFileName = "driver-certificate.jpg",
            StoredFileName = $"{Guid.NewGuid():N}.jpg",
            StorageProvider = FileStorageProvider.LocalFileSystem,
            StorageContainer = "test",
            StoragePath = $"driver-certificates/{Guid.NewGuid():N}.jpg",
            FileExtension = ".jpg",
            ContentType = "image/jpeg",
            FileSize = 1024,
            FileHash = RandomNumberGenerator.GetBytes(32),
            FileCategory = fileCategory,
            FileStatus = fileStatus,
            UploadedByUserId = uploadedByUserId,
            UploadedAt = now,

            // 必须遵守 CK_FileRecords_DeletedAt 约束。
            DeletedAt = fileStatus == FileStatus.Deleted ? now : null,

            CreatedAt = now
        };

        dbContext.FileRecords.Add(file);
        await dbContext.SaveChangesAsync();

        return file.Id;
    }

    /// <summary>
    /// 换发时原版本处于待审核：自动作废为已拒绝并写入固定文案，
    /// 审核人为空（系统自动），新版本为当前版本且未提交。
    /// </summary>
    [TestMethod]
    public async Task CreateNewVersion_WhenOriginalPending_ShouldAutoVoidOldVersion()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard,
                CertificateNumber = "110101199001018888"
            });

        await SeedManualAuditAsync(dbContext);

        // 提交审核使原版本进入待审核。
        await service.SubmitAuditAsync(
            userId,
            certificateId,
            await GetCertificateRowVersionAsync(dbContext, certificateId));

        dbContext.ChangeTracker.Clear();

        var beforeRenewal = await dbContext.DriverCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            DriverCertificateStatus.Pending,
            beforeRenewal.CertificateStatus);
        var submittedAt = beforeRenewal.UpdatedAt;

        // 换发生成新版本。
        var newCertificateId = await service.CreateNewVersionAsync(
            userId,
            certificateId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard,
                CertificateNumber = "110101199001018888"
            });

        dbContext.ChangeTracker.Clear();

        var all = await dbContext.DriverCertificates
            .Where(x => x.DriverId == driverId)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, all.Count);

        // 老版本：历史版本 + 已拒绝 + 固定文案 + 系统自动（审核人为空）。
        var oldVersion = all.Single(x => x.Id == certificateId);
        Assert.IsFalse(oldVersion.IsCurrent);
        Assert.AreEqual(
            DriverCertificateStatus.Rejected,
            oldVersion.CertificateStatus);
        Assert.AreEqual(
            "提交新版本，老版本自动作废",
            oldVersion.AuditRemark);
        Assert.IsNull(oldVersion.AuditedByUserId);
        Assert.IsNotNull(oldVersion.AuditedAt);
        Assert.IsTrue(oldVersion.UpdatedAt > submittedAt);

        // 新版本：当前版本 + 未提交 + 审核记录为空。
        var newVersion = all.Single(x => x.Id == newCertificateId);
        Assert.IsTrue(newVersion.IsCurrent);
        Assert.AreEqual(
            DriverCertificateStatus.NotSubmitted,
            newVersion.CertificateStatus);
        Assert.IsNull(newVersion.AuditRemark);
        Assert.IsNull(newVersion.AuditedByUserId);
    }

    /// <summary>
    /// 已通过的老版本换发后保持已通过状态与审核记录，不作废。
    /// </summary>
    [TestMethod]
    public async Task CreateNewVersion_WhenOriginalApproved_ShouldNotWriteAutoVoidRemark()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.DrivingLicense,
                CertificateNumber = "110101199001011234"
            });

        await SeedManualAuditAsync(dbContext);

        await service.SubmitAuditAsync(
            userId,
            certificateId,
            await GetCertificateRowVersionAsync(dbContext, certificateId));

        await service.ApproveAsync(
            auditorUserId,
            certificateId,
            new ReviewDriverCertificateRequest
            {
                RowVersion = await GetCertificateRowVersionAsync(
                    dbContext,
                    certificateId),
                AuditRemark = "材料齐全"
            });

        dbContext.ChangeTracker.Clear();

        var newCertificateId = await service.CreateNewVersionAsync(
            userId,
            certificateId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.DrivingLicense,
                CertificateNumber = "110101199001011234"
            });

        dbContext.ChangeTracker.Clear();

        var oldVersion = await dbContext.DriverCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.IsFalse(oldVersion.IsCurrent);
        Assert.AreEqual(
            DriverCertificateStatus.Approved,
            oldVersion.CertificateStatus);
        Assert.AreEqual("材料齐全", oldVersion.AuditRemark);
        Assert.AreEqual(auditorUserId, oldVersion.AuditedByUserId);
    }

    private static async Task<long> CreateCertificateDirectAsync(
        CityRelayDbContext dbContext,
        long driverId,
        DriverCertificateType certificateType,
        DriverCertificateStatus status,
        bool isCurrent = true,
        string? auditRemark = null,
        long? auditedByUserId = null)
    {
        var now = DateTime.UtcNow;

        var certificate = new Domain.Entities.Drivers.DriverCertificate
        {
            CertificateNo = Guid.NewGuid().ToString("N"),
            DriverId = driverId,
            CertificateType = certificateType,
            IsCurrent = isCurrent,
            CertificateStatus = status,
            AuditRemark = auditRemark,
            AuditedByUserId = auditedByUserId,
            AuditedAt = auditedByUserId.HasValue || auditRemark is not null
                ? now
                : null,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.DriverCertificates.Add(certificate);
        await dbContext.SaveChangesAsync();

        return certificate.Id;
    }

    /// <summary>
    /// 人工审核开关默认关闭（无配置）：提交审核直接自动通过，
    /// 写入固定意见与空审核人，且有效证件即时满足证件有效判定。
    /// </summary>
    [TestMethod]
    public async Task SubmitAudit_WhenManualAuditDisabledByDefault_ShouldAutoApproveImmediately()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard,
                CertificateNumber = "110101199001011234",
                ExpiryDate = new DateOnly(2030, 1, 1)
            });

        dbContext.ChangeTracker.Clear();

        await service.SubmitAuditAsync(
            userId,
            certificateId,
            await GetCertificateRowVersionAsync(dbContext, certificateId));

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            DriverCertificateStatus.Approved,
            certificate.CertificateStatus);
        Assert.AreEqual(
            DriverCertificateService.AutoApproveAuditRemark,
            certificate.AuditRemark);
        Assert.IsNull(certificate.AuditedByUserId);
        Assert.IsNotNull(certificate.AuditedAt);

        // 自动通过且未过期的证件即时满足证件有效性判定。
        Assert.IsTrue(DriverQualificationRules.IsCertificateEffective(
            certificate.CertificateStatus,
            certificate.ExpiryDate,
            DateOnly.FromDateTime(DateTime.UtcNow)));
    }

    /// <summary>
    /// 人工审核未启用时，被拒绝证件重新提交同样自动通过并覆盖为固定意见。
    /// </summary>
    [TestMethod]
    public async Task SubmitAudit_WhenRejectedAndManualAuditDisabled_ShouldAutoApprove()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await CreateCertificateDirectAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Rejected,
            auditRemark: "照片模糊",
            auditedByUserId: auditorUserId);

        await service.SubmitAuditAsync(
            userId,
            certificateId,
            await GetCertificateRowVersionAsync(dbContext, certificateId));

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            DriverCertificateStatus.Approved,
            certificate.CertificateStatus);
        Assert.AreEqual(
            DriverCertificateService.AutoApproveAuditRemark,
            certificate.AuditRemark);
        Assert.IsNull(certificate.AuditedByUserId);
        Assert.IsNotNull(certificate.AuditedAt);
    }

    /// <summary>
    /// 人工审核开关显式开启：提交审核进入待审核，等待人工审核。
    /// </summary>
    [TestMethod]
    public async Task SubmitAudit_WhenManualAuditEnabled_ShouldEnterPending()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        await SeedManualAuditAsync(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        var certificateId = await service.CreateAsync(
            userId,
            driverId,
            new CreateDriverCertificateRequest
            {
                CertificateType = DriverCertificateType.IdentityCard,
                CertificateNumber = "110101199001011234"
            });

        dbContext.ChangeTracker.Clear();

        await service.SubmitAuditAsync(
            userId,
            certificateId,
            await GetCertificateRowVersionAsync(dbContext, certificateId));

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.DriverCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            DriverCertificateStatus.Pending,
            certificate.CertificateStatus);
        Assert.IsNull(certificate.AuditRemark);
        Assert.IsNull(certificate.AuditedByUserId);
        Assert.IsNull(certificate.AuditedAt);
    }

    /// <summary>
    /// 开关状态查询：默认关闭；true 开启；非法值与禁用配置按默认关闭处理；
    /// 待审核数量仅统计当前版本待审核证件。
    /// </summary>
    [TestMethod]
    public async Task GetToggleState_ShouldReflectConfigurationAndPendingCount()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var otherOwnerUserId = await CreateUserAsync(dbContext, "另一司机");
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);
        var otherDriverId = await CreateDriverAsync(dbContext, otherOwnerUserId);

        // 当前版本待审核 ×2；历史版本待审核 ×1；未提交 ×1。
        await CreateCertificateDirectAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Pending);
        await CreateCertificateDirectAsync(
            dbContext,
            otherDriverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Pending);
        await CreateCertificateDirectAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Pending,
            isCurrent: false);
        await CreateCertificateDirectAsync(
            dbContext,
            otherDriverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.NotSubmitted);

        dbContext.ChangeTracker.Clear();

        // 默认：无配置 → 人工审核关闭，待审核数量 2。
        var state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);
        Assert.AreEqual(2, state.PendingCount);

        // 普通用户（无 DRIVER_AUDIT）：可读取开关状态，待审核数量返回 0。
        var normalState = await service.GetToggleStateAsync(ownerUserId);
        Assert.IsFalse(normalState.ManualAuditEnabled);
        Assert.AreEqual(0, normalState.PendingCount);

        // 配置为 true → 人工审核开启。
        await SeedManualAuditAsync(dbContext, "true");
        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsTrue(state.ManualAuditEnabled);
        Assert.AreEqual(2, state.PendingCount);

        // 配置值非法 → 按默认关闭处理。
        var config = await dbContext.SystemConfigurations.SingleAsync();
        config.ConfigValue = "abc";
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);

        // 配置禁用 → 按默认关闭处理。
        config = await dbContext.SystemConfigurations.SingleAsync();
        config.ConfigValue = "true";
        config.IsEnabled = false;
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);
    }

    /// <summary>
    /// 一键自动通过：仅处理当前版本待审核证件，历史版本与其他状态保持不变，
    /// 返回处理数量并写入审计日志。
    /// </summary>
    [TestMethod]
    public async Task AutoApprovePending_ShouldApproveCurrentPendingAndWriteAuditLog()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var otherOwnerUserId = await CreateUserAsync(dbContext, "另一司机");
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);
        var otherDriverId = await CreateDriverAsync(dbContext, otherOwnerUserId);

        var pendingId1 = await CreateCertificateDirectAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Pending);
        var pendingId2 = await CreateCertificateDirectAsync(
            dbContext,
            otherDriverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Pending);
        var historicalPendingId = await CreateCertificateDirectAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Pending,
            isCurrent: false);
        var notSubmittedId = await CreateCertificateDirectAsync(
            dbContext,
            otherDriverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.NotSubmitted);
        var rejectedId = await CreateCertificateDirectAsync(
            dbContext,
            driverId,
            DriverCertificateType.QualificationCertificate,
            DriverCertificateStatus.Rejected,
            auditRemark: "材料不清晰");

        var result = await service.AutoApprovePendingAsync(auditorUserId);

        Assert.AreEqual(2, result.ApprovedCount);

        dbContext.ChangeTracker.Clear();

        var approved = await dbContext.DriverCertificates
            .Where(x => x.Id == pendingId1 || x.Id == pendingId2)
            .ToListAsync();

        Assert.IsTrue(approved.All(
            x => x.CertificateStatus == DriverCertificateStatus.Approved
                && x.AuditRemark == DriverCertificateService.AutoApproveAuditRemark
                && x.AuditedByUserId == null
                && x.AuditedAt != null));

        var historicalPending = await dbContext.DriverCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == historicalPendingId);
        Assert.AreEqual(
            DriverCertificateStatus.Pending,
            historicalPending.CertificateStatus);
        Assert.IsNull(historicalPending.AuditRemark);

        var notSubmitted = await dbContext.DriverCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == notSubmittedId);
        Assert.AreEqual(
            DriverCertificateStatus.NotSubmitted,
            notSubmitted.CertificateStatus);

        var rejected = await dbContext.DriverCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == rejectedId);
        Assert.AreEqual(
            DriverCertificateStatus.Rejected,
            rejected.CertificateStatus);
        Assert.AreEqual("材料不清晰", rejected.AuditRemark);

        var auditLog = await dbContext.AuditLogs
            .SingleAsync(x => x.ActionCode
                == AuditLogCodes.Actions.DriverCertificateAuditAutoApprove);

        Assert.AreEqual(AuditActionResult.Success, auditLog.ActionResult);
        Assert.AreEqual(auditorUserId, auditLog.ActorUserId);
        Assert.AreEqual(AuditLogCodes.Modules.Driver, auditLog.ModuleCode);
        StringAssert.Contains(auditLog.ActionSummary, "2");
    }

    /// <summary>
    /// 人工审核开关开启时，一键自动通过被拒绝且不改写任何证件。
    /// </summary>
    [TestMethod]
    public async Task AutoApprovePending_WhenManualAuditEnabled_ShouldThrow()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        await SeedManualAuditAsync(dbContext, "true");

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        var pendingId = await CreateCertificateDirectAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Pending);

        var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.AutoApprovePendingAsync(auditorUserId));

        Assert.AreEqual("人工审核开关开启时不能批量自动通过。", exception.Message);

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.DriverCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == pendingId);
        Assert.AreEqual(
            DriverCertificateStatus.Pending,
            certificate.CertificateStatus);

        Assert.AreEqual(
            0,
            await dbContext.AuditLogs.CountAsync(x => x.ActionCode
                == AuditLogCodes.Actions.DriverCertificateAuditAutoApprove));
    }

    /// <summary>
    /// 无 DRIVER_AUDIT 权限执行一键自动通过：拒绝并写入失败审计。
    /// </summary>
    [TestMethod]
    public async Task AutoApprovePending_WithoutPermission_ShouldDenyAndWriteFailureAudit()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var normalUserId = await CreateUserAsync(dbContext, "普通用户");
        var ownerUserId = await CreateUserAsync(dbContext, "司机");
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        var pendingId = await CreateCertificateDirectAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Pending);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.AutoApprovePendingAsync(normalUserId));

        dbContext.ChangeTracker.Clear();

        var failureAudit = await dbContext.AuditLogs
            .SingleAsync(x => x.ActionCode == AuditLogCodes.Actions.AccessDenied);

        Assert.AreEqual(AuditActionResult.Failure, failureAudit.ActionResult);
        Assert.AreEqual(normalUserId, failureAudit.ActorUserId);
        StringAssert.Contains(failureAudit.ActionSummary, "DRIVER_AUDIT");

        var certificate = await dbContext.DriverCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == pendingId);
        Assert.AreEqual(
            DriverCertificateStatus.Pending,
            certificate.CertificateStatus);
    }
}
