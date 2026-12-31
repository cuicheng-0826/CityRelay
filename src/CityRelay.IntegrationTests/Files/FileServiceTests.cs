using System.Security.Cryptography;
using CityRelay.Application.Files.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Storage;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Quotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Files;

/// <summary>
/// 文件管理服务集成测试（DB13）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class FileServiceTests
{
    private string _rootPath = string.Empty;
    private FileStorageOptions _options = null!;

    [TestInitialize]
    public void Initialize()
    {
        _rootPath = FileTestHelper.CreateTempRoot();
        _options = FileTestHelper.CreateOptions(_rootPath);
    }

    [TestCleanup]
    public void Cleanup()
    {
        FileTestHelper.CleanupTempRoot(_rootPath);
    }

    [TestMethod]
    public async Task Upload_ShouldPersistMetadataPhysicalFileAndAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext, "上传用户");
        var service = FileTestHelper.CreateFileService(dbContext, _options);
        var bytes = FileTestHelper.PngBytes;

        var result = await service.UploadAsync(
            ownerId,
            FileTestHelper.CreateUploadRequest(bytes));

        Assert.IsTrue(result.Id > 0);
        Assert.IsTrue(result.FileNo.StartsWith('F'));
        Assert.AreEqual("photo.png", result.OriginalFileName);
        Assert.AreEqual(".png", result.FileExtension);
        Assert.AreEqual("image/png", result.ContentType);
        Assert.AreEqual(bytes.LongLength, result.FileSize);
        Assert.AreEqual(FileCategory.UserAvatar, result.FileCategory);
        Assert.AreEqual(FileStatus.Active, result.FileStatus);
        Assert.AreEqual(ownerId, result.UploadedByUserId);
        Assert.IsNull(result.DeletedAt);

        dbContext.ChangeTracker.Clear();

        var record = await dbContext.FileRecords
            .AsNoTracking()
            .SingleAsync(x => x.Id == result.Id);

        Assert.AreEqual(FileStorageProvider.LocalFileSystem, record.StorageProvider);
        Assert.AreEqual(FileTestHelper.Container, record.StorageContainer);
        Assert.IsTrue(record.StoragePath.StartsWith("avatars/"));
        Assert.IsTrue(record.StoragePath.EndsWith(".png"));
        CollectionAssert.AreEqual(SHA256.HashData(bytes), record.FileHash);

        var physicalPath = FileTestHelper.GetPhysicalPath(_options, record);
        Assert.IsTrue(File.Exists(physicalPath));
        CollectionAssert.AreEqual(bytes, await File.ReadAllBytesAsync(physicalPath));

        var audit = await dbContext.AuditLogs.AsNoTracking().SingleAsync();
        Assert.AreEqual(FileTestHelper.TraceId, audit.TraceId);
        Assert.AreEqual(AuditOperatorType.NormalUser, audit.ActorType);
        Assert.AreEqual(ownerId, audit.ActorUserId);
        Assert.AreEqual(AuditLogCodes.Modules.File, audit.ModuleCode);
        Assert.AreEqual(AuditLogCodes.Actions.FileUpload, audit.ActionCode);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.File, audit.ResourceType);
        Assert.AreEqual(result.FileNo, audit.ResourceId);
        Assert.AreEqual(AuditActionResult.Success, audit.ActionResult);
        Assert.AreEqual(FileTestHelper.ClientIp, audit.ClientIp);
        Assert.AreEqual(FileTestHelper.UserAgent, audit.UserAgent);
        Assert.IsTrue(audit.CreatedAt > DateTime.UtcNow.AddMinutes(-5));
    }

    [TestMethod]
    public async Task Upload_ShouldRejectForgedMimeWithoutWritingMetadataOrFile()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext);
        var service = FileTestHelper.CreateFileService(dbContext, _options);

        var exception = await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.UploadAsync(
                ownerId,
                FileTestHelper.CreateUploadRequest(
                    FileTestHelper.PngBytes,
                    FileCategory.UserAvatar,
                    "forged.jpg",
                    "image/jpeg")));

        StringAssert.Contains(exception.Message, "不符");
        Assert.AreEqual(0, await dbContext.FileRecords.CountAsync());
        Assert.AreEqual(0, await dbContext.AuditLogs.CountAsync());
        Assert.IsFalse(HasAnyStoredFile());
    }

    [TestMethod]
    public async Task Upload_ShouldRejectUnknownContentExtensionMismatchAndReservedCategory()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext);
        var service = FileTestHelper.CreateFileService(dbContext, _options);

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.UploadAsync(
                ownerId,
                FileTestHelper.CreateUploadRequest(
                    "not-a-real-image"u8.ToArray(),
                    FileCategory.UserAvatar,
                    "fake.png",
                    "image/png")));

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.UploadAsync(
                ownerId,
                FileTestHelper.CreateUploadRequest(
                    FileTestHelper.PngBytes,
                    FileCategory.UserAvatar,
                    "photo.jpg",
                    "image/png")));

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.UploadAsync(
                ownerId,
                FileTestHelper.CreateUploadRequest(
                    FileTestHelper.PdfBytes,
                    FileCategory.UserAvatar,
                    "doc.pdf",
                    "application/pdf")));

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.UploadAsync(
                ownerId,
                FileTestHelper.CreateUploadRequest(
                    FileTestHelper.PngBytes,
                    FileCategory.Reserved6,
                    "photo.png",
                    "image/png")));

        Assert.AreEqual(0, await dbContext.FileRecords.CountAsync());
        Assert.IsFalse(HasAnyStoredFile());
    }

    [TestMethod]
    public async Task Upload_ShouldAllowPdfForDriverCertificateAndRejectOversize()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext);
        var service = FileTestHelper.CreateFileService(dbContext, _options);

        var result = await service.UploadAsync(
            ownerId,
            FileTestHelper.CreateUploadRequest(
                FileTestHelper.PdfBytes,
                FileCategory.DriverCertificate,
                "license.pdf",
                "application/pdf"));

        Assert.AreEqual(FileCategory.DriverCertificate, result.FileCategory);
        Assert.AreEqual("application/pdf", result.ContentType);

        var smallOptions = FileTestHelper.CreateOptions(_rootPath, maxSizeBytes: 5);
        var smallService = FileTestHelper.CreateFileService(dbContext, smallOptions);

        var exception = await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => smallService.UploadAsync(
                ownerId,
                FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes)));

        StringAssert.Contains(exception.Message, "不能超过");
        Assert.AreEqual(1, await dbContext.FileRecords.CountAsync());
    }

    [TestMethod]
    public async Task Upload_ShouldRejectInactiveOrMissingOperator()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var disabledUserId = await FileTestHelper.CreateUserAsync(
            dbContext,
            "禁用用户",
            UserStatus.Disabled);
        var service = FileTestHelper.CreateFileService(dbContext, _options);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.UploadAsync(
                disabledUserId,
                FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes)));

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => service.UploadAsync(
                999999,
                FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes)));

        Assert.AreEqual(0, await dbContext.FileRecords.CountAsync());
    }

    [TestMethod]
    public async Task Get_ShouldAllowOwnerAndBackendRoles_RejectOtherUsers()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext, "上传者");
        var otherId = await FileTestHelper.CreateUserAsync(dbContext, "其他用户");
        var auditorId = await FileTestHelper.CreateUserAsync(dbContext, "审核员");
        var adminId = await FileTestHelper.CreateUserAsync(dbContext, "管理员");
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            auditorId,
            PlatformRoleCodes.PlatformAuditor);
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            adminId,
            PlatformRoleCodes.PlatformAdmin);

        var service = FileTestHelper.CreateFileService(dbContext, _options);

        var uploaded = await service.UploadAsync(
            ownerId,
            FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes));

        var ownerResult = await service.GetAsync(ownerId, uploaded.Id);
        Assert.AreEqual(uploaded.FileNo, ownerResult.FileNo);

        var auditorResult = await service.GetAsync(auditorId, uploaded.Id);
        Assert.AreEqual(uploaded.Id, auditorResult.Id);

        var adminResult = await service.GetAsync(adminId, uploaded.Id);
        Assert.AreEqual(uploaded.Id, adminResult.Id);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetAsync(otherId, uploaded.Id));

        var failureAudit = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Failure)
            .SingleAsync();

        Assert.AreEqual(otherId, failureAudit.ActorUserId);
        Assert.AreEqual(AuditLogCodes.Actions.FileAccess, failureAudit.ActionCode);
        Assert.AreEqual(AuditActionResult.Failure, failureAudit.ActionResult);
    }

    [TestMethod]
    public async Task Get_ShouldRejectWhenBackendRoleDisabled()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext);
        var disabledAuditorId = await FileTestHelper.CreateUserAsync(dbContext, "禁用审核员");
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            disabledAuditorId,
            PlatformRoleCodes.PlatformAuditor,
            enabled: false);

        var service = FileTestHelper.CreateFileService(dbContext, _options);
        var uploaded = await service.UploadAsync(
            ownerId,
            FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes));

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetAsync(disabledAuditorId, uploaded.Id));
    }

    [TestMethod]
    public async Task OpenContent_ShouldReturnBytesForOwnerAndAuditor_AndAuditAccess()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext);
        var otherId = await FileTestHelper.CreateUserAsync(dbContext, "其他用户");
        var auditorId = await FileTestHelper.CreateUserAsync(dbContext, "审核员");
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            auditorId,
            PlatformRoleCodes.PlatformAuditor);

        var service = FileTestHelper.CreateFileService(dbContext, _options);
        var bytes = FileTestHelper.PngBytes;
        var uploaded = await service.UploadAsync(
            ownerId,
            FileTestHelper.CreateUploadRequest(bytes));

        await using (var ownerStream = (await service.OpenContentAsync(ownerId, uploaded.Id)).Content)
        {
            using var buffer = new MemoryStream();
            await ownerStream.CopyToAsync(buffer);
            CollectionAssert.AreEqual(bytes, buffer.ToArray());
        }

        await using (var auditorStream = (await service.OpenContentAsync(auditorId, uploaded.Id)).Content)
        {
            using var buffer = new MemoryStream();
            await auditorStream.CopyToAsync(buffer);
            CollectionAssert.AreEqual(bytes, buffer.ToArray());
        }

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.OpenContentAsync(otherId, uploaded.Id));

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.FileDownload ||
                        x.ActionCode == AuditLogCodes.Actions.FileAccess)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(3, audits.Count);

        var ownerDownload = audits[0];
        Assert.AreEqual(AuditOperatorType.NormalUser, ownerDownload.ActorType);
        Assert.AreEqual(ownerId, ownerDownload.ActorUserId);
        Assert.AreEqual(AuditActionResult.Success, ownerDownload.ActionResult);

        var auditorDownload = audits[1];
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, auditorDownload.ActorType);
        Assert.AreEqual(auditorId, auditorDownload.ActorUserId);
        Assert.AreEqual(AuditActionResult.Success, auditorDownload.ActionResult);

        var denied = audits[2];
        Assert.AreEqual(otherId, denied.ActorUserId);
        Assert.AreEqual(AuditOperatorType.NormalUser, denied.ActorType);
        Assert.AreEqual(AuditActionResult.Failure, denied.ActionResult);
    }

    [TestMethod]
    public async Task OpenContent_MissingPhysicalFile_ShouldMarkStorageError()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext);
        var service = FileTestHelper.CreateFileService(dbContext, _options);

        var uploaded = await service.UploadAsync(
            ownerId,
            FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes));

        dbContext.ChangeTracker.Clear();

        var record = await dbContext.FileRecords
            .AsNoTracking()
            .SingleAsync(x => x.Id == uploaded.Id);

        File.Delete(FileTestHelper.GetPhysicalPath(_options, record));

        var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.OpenContentAsync(ownerId, uploaded.Id));

        StringAssert.Contains(exception.Message, "存储异常");

        dbContext.ChangeTracker.Clear();

        var reloaded = await dbContext.FileRecords
            .AsNoTracking()
            .SingleAsync(x => x.Id == uploaded.Id);

        Assert.AreEqual(FileStatus.StorageError, reloaded.FileStatus);
        Assert.IsNull(reloaded.DeletedAt);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.OpenContentAsync(ownerId, uploaded.Id));

        var failureAudit = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Failure)
            .SingleAsync();

        Assert.AreEqual(AuditLogCodes.Actions.FileAccess, failureAudit.ActionCode);
        Assert.AreEqual(uploaded.FileNo, failureAudit.ResourceId);
    }

    [TestMethod]
    public async Task Delete_ReferencedFile_ShouldBeRejectedAndAudited()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext);
        var service = FileTestHelper.CreateFileService(dbContext, _options);

        var uploaded = await service.UploadAsync(
            ownerId,
            FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes));

        await dbContext.Users
            .Where(x => x.Id == ownerId)
            .ExecuteUpdateAsync(x => x.SetProperty(u => u.AvatarFileId, uploaded.Id));

        var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.DeleteAsync(ownerId, uploaded.Id));

        StringAssert.Contains(exception.Message, "业务引用");

        dbContext.ChangeTracker.Clear();

        var record = await dbContext.FileRecords
            .AsNoTracking()
            .SingleAsync(x => x.Id == uploaded.Id);

        Assert.AreEqual(FileStatus.Active, record.FileStatus);
        Assert.IsNull(record.DeletedAt);

        var failureAudit = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.FileDelete &&
                        x.ActionResult == AuditActionResult.Failure)
            .SingleAsync();

        Assert.AreEqual(ownerId, failureAudit.ActorUserId);
        Assert.AreEqual(uploaded.FileNo, failureAudit.ResourceId);
    }

    [TestMethod]
    public async Task Delete_ReferencedByFreightAttachment_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext);
        var service = FileTestHelper.CreateFileService(dbContext, _options);

        var uploaded = await service.UploadAsync(
            ownerId,
            FileTestHelper.CreateUploadRequest(
                FileTestHelper.PngBytes,
                FileCategory.FreightImage,
                "cargo.png",
                "image/png"));

        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext,
            ownerId);

        dbContext.FreightAttachments.Add(
            new FreightAttachment
            {
                FreightId = freightId,
                FileId = uploaded.Id,
                AttachmentType = FreightAttachmentType.CargoImage,
                SortOrder = 0,
                CreatedAt = DateTime.UtcNow
            });

        await dbContext.SaveChangesAsync();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.DeleteAsync(ownerId, uploaded.Id));
    }

    [TestMethod]
    public async Task Delete_UnreferencedFile_ShouldLogicallyDeleteAndRemovePhysicalFile()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext);
        var service = FileTestHelper.CreateFileService(dbContext, _options);

        var uploaded = await service.UploadAsync(
            ownerId,
            FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes));

        dbContext.ChangeTracker.Clear();

        var record = await dbContext.FileRecords
            .AsNoTracking()
            .SingleAsync(x => x.Id == uploaded.Id);

        var physicalPath = FileTestHelper.GetPhysicalPath(_options, record);
        Assert.IsTrue(File.Exists(physicalPath));

        await service.DeleteAsync(ownerId, uploaded.Id);

        dbContext.ChangeTracker.Clear();

        var deleted = await dbContext.FileRecords
            .AsNoTracking()
            .SingleAsync(x => x.Id == uploaded.Id);

        Assert.AreEqual(FileStatus.Deleted, deleted.FileStatus);
        Assert.IsNotNull(deleted.DeletedAt);
        Assert.IsFalse(File.Exists(physicalPath));

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.OpenContentAsync(ownerId, uploaded.Id));

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.DeleteAsync(ownerId, uploaded.Id));

        var successAudit = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x => x.ActionCode == AuditLogCodes.Actions.FileDelete &&
                              x.ActionResult == AuditActionResult.Success);

        Assert.AreEqual(ownerId, successAudit.ActorUserId);
        Assert.AreEqual(AuditOperatorType.NormalUser, successAudit.ActorType);
        Assert.AreEqual(uploaded.FileNo, successAudit.ResourceId);
    }

    [TestMethod]
    public async Task Delete_ByAdmin_ShouldSucceed_AndNonOwnerNonAdminShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext, "上传者");
        var otherId = await FileTestHelper.CreateUserAsync(dbContext, "其他用户");
        var auditorId = await FileTestHelper.CreateUserAsync(dbContext, "审核员");
        var adminId = await FileTestHelper.CreateUserAsync(dbContext, "管理员");
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            auditorId,
            PlatformRoleCodes.PlatformAuditor);
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            adminId,
            PlatformRoleCodes.PlatformAdmin);

        var service = FileTestHelper.CreateFileService(dbContext, _options);
        var uploaded = await service.UploadAsync(
            ownerId,
            FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes));

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.DeleteAsync(otherId, uploaded.Id));
        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.DeleteAsync(auditorId, uploaded.Id));

        await service.DeleteAsync(adminId, uploaded.Id);

        var record = await dbContext.FileRecords
            .AsNoTracking()
            .SingleAsync(x => x.Id == uploaded.Id);

        Assert.AreEqual(FileStatus.Deleted, record.FileStatus);

        var deleteAudits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.FileDelete)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(3, deleteAudits.Count);
        Assert.AreEqual(AuditActionResult.Failure, deleteAudits[0].ActionResult);
        Assert.AreEqual(otherId, deleteAudits[0].ActorUserId);
        Assert.AreEqual(AuditActionResult.Failure, deleteAudits[1].ActionResult);
        Assert.AreEqual(auditorId, deleteAudits[1].ActorUserId);
        Assert.AreEqual(AuditActionResult.Success, deleteAudits[2].ActionResult);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, deleteAudits[2].ActorType);
        Assert.AreEqual(adminId, deleteAudits[2].ActorUserId);
    }

    [TestMethod]
    public async Task GetList_ShouldScopeToOwner_AndAllowBackendAll()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var owner1 = await FileTestHelper.CreateUserAsync(dbContext, "货主一");
        var owner2 = await FileTestHelper.CreateUserAsync(dbContext, "货主二");
        var adminId = await FileTestHelper.CreateUserAsync(dbContext, "管理员");
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            adminId,
            PlatformRoleCodes.PlatformAdmin);

        var service = FileTestHelper.CreateFileService(dbContext, _options);

        await service.UploadAsync(
            owner1,
            FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes));
        await service.UploadAsync(
            owner1,
            FileTestHelper.CreateUploadRequest(
                FileTestHelper.JpegBytes,
                FileCategory.FreightImage,
                "cargo.jpg",
                "image/jpeg"));
        await service.UploadAsync(
            owner2,
            FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes));

        var owner1Page = await service.GetListAsync(owner1, new FileQueryRequest());

        Assert.AreEqual(2, owner1Page.TotalCount);
        Assert.IsTrue(owner1Page.Items.All(x => x.UploadedByUserId == owner1));

        var filtered = await service.GetListAsync(
            owner1,
            new FileQueryRequest { FileCategory = FileCategory.FreightImage });

        Assert.AreEqual(1, filtered.TotalCount);
        Assert.AreEqual(FileCategory.FreightImage, filtered.Items[0].FileCategory);

        var forcedOwnerScope = await service.GetListAsync(
            owner1,
            new FileQueryRequest { UploadedByUserId = owner2 });

        Assert.AreEqual(2, forcedOwnerScope.TotalCount);

        var adminAll = await service.GetListAsync(adminId, new FileQueryRequest());
        Assert.AreEqual(3, adminAll.TotalCount);

        var adminFiltered = await service.GetListAsync(
            adminId,
            new FileQueryRequest { UploadedByUserId = owner1 });

        Assert.AreEqual(2, adminFiltered.TotalCount);

        var paged = await service.GetListAsync(
            adminId,
            new FileQueryRequest { PageNumber = 2, PageSize = 2 });

        Assert.AreEqual(3, paged.TotalCount);
        Assert.AreEqual(2, paged.PageNumber);
        Assert.AreEqual(1, paged.Items.Count);

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.GetListAsync(
                owner1,
                new FileQueryRequest { PageNumber = 0 }));
    }

    [TestMethod]
    public async Task AuditLogs_ShouldBeAppendOnly()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await FileTestHelper.CreateUserAsync(dbContext);
        var service = FileTestHelper.CreateFileService(dbContext, _options);

        await service.UploadAsync(
            ownerId,
            FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes));

        dbContext.ChangeTracker.Clear();

        var auditId = await dbContext.AuditLogs
            .AsNoTracking()
            .Select(x => x.Id)
            .SingleAsync();

        await using (var modifyContext = testDb.CreateDbContext())
        {
            var audit = await modifyContext.AuditLogs.SingleAsync(x => x.Id == auditId);
            audit.ActionSummary = "篡改摘要";

            await Assert.ThrowsExceptionAsync<InvalidOperationException>(
                () => modifyContext.SaveChangesAsync());
        }

        await using (var deleteContext = testDb.CreateDbContext())
        {
            var audit = await deleteContext.AuditLogs.SingleAsync(x => x.Id == auditId);
            deleteContext.AuditLogs.Remove(audit);

            await Assert.ThrowsExceptionAsync<InvalidOperationException>(
                () => deleteContext.SaveChangesAsync());
        }

        var original = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x => x.Id == auditId);

        Assert.AreEqual(AuditLogCodes.Actions.FileUpload, original.ActionCode);
        Assert.AreEqual(1, await dbContext.AuditLogs.CountAsync());
    }

    private bool HasAnyStoredFile()
    {
        var containerPath = Path.Combine(_rootPath, FileTestHelper.Container);
        return Directory.Exists(containerPath) &&
               Directory.EnumerateFiles(containerPath, "*", SearchOption.AllDirectories).Any();
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
