using CityRelay.Application.Drivers.Models;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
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
            RbacTestHelper.CreateAuditWriter(dbContext));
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
}
