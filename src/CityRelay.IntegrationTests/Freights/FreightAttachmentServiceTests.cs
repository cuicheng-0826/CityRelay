using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Freights;

/// <summary>
/// 货源附件服务集成测试（DB06）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class FreightAttachmentServiceTests
{
    private static FreightAttachmentService CreateService(
        CityRelayDbContext dbContext)
    {
        return new FreightAttachmentService(dbContext);
    }

    [TestMethod]
    public async Task Add_ShouldCreateAttachment()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId);

        var fileId = await FreightTestHelper.CreateFileAsync(
            dbContext,
            publisherId);

        dbContext.ChangeTracker.Clear();

        var attachmentId = await service.AddAsync(
            publisherId,
            freightId,
            new AddFreightAttachmentRequest
            {
                FileId = fileId,
                AttachmentType = FreightAttachmentType.CargoImage,
                SortOrder = 1
            });

        dbContext.ChangeTracker.Clear();

        var attachment = await dbContext.FreightAttachments
            .SingleAsync(x => x.Id == attachmentId);

        Assert.AreEqual(freightId, attachment.FreightId);
        Assert.AreEqual(fileId, attachment.FileId);
        Assert.AreEqual(
            FreightAttachmentType.CargoImage,
            attachment.AttachmentType);
        Assert.AreEqual(1, attachment.SortOrder);
    }

    [TestMethod]
    public async Task Add_WhenFileOwnedByOtherUser_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext);
        var otherUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "他人");

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId);

        var fileId = await FreightTestHelper.CreateFileAsync(
            dbContext,
            otherUserId);

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.AddAsync(
                publisherId,
                freightId,
                new AddFreightAttachmentRequest
                {
                    FileId = fileId,
                    AttachmentType = FreightAttachmentType.CargoImage
                }));

        dbContext.ChangeTracker.Clear();

        Assert.AreEqual(
            0,
            await dbContext.FreightAttachments.CountAsync(
                x => x.FreightId == freightId));
    }

    [TestMethod]
    public async Task Add_WhenFileCategoryMismatch_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId);

        // 司机证件分类不能作为货源图片附件。
        var fileId = await FreightTestHelper.CreateFileAsync(
            dbContext,
            publisherId,
            fileCategory: FileCategory.DriverCertificate);

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.AddAsync(
                publisherId,
                freightId,
                new AddFreightAttachmentRequest
                {
                    FileId = fileId,
                    AttachmentType = FreightAttachmentType.CargoImage
                }));
    }

    [TestMethod]
    public async Task Add_WhenDuplicated_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId);

        var fileId = await FreightTestHelper.CreateFileAsync(
            dbContext,
            publisherId);

        dbContext.ChangeTracker.Clear();

        await service.AddAsync(
            publisherId,
            freightId,
            new AddFreightAttachmentRequest
            {
                FileId = fileId,
                AttachmentType = FreightAttachmentType.CargoImage
            });

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.AddAsync(
                publisherId,
                freightId,
                new AddFreightAttachmentRequest
                {
                    FileId = fileId,
                    AttachmentType = FreightAttachmentType.CargoImage
                }));
    }

    [TestMethod]
    public async Task Remove_ShouldDeleteAttachmentAndKeepFile()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId);

        var fileId = await FreightTestHelper.CreateFileAsync(
            dbContext,
            publisherId);

        dbContext.ChangeTracker.Clear();

        var attachmentId = await service.AddAsync(
            publisherId,
            freightId,
            new AddFreightAttachmentRequest
            {
                FileId = fileId,
                AttachmentType = FreightAttachmentType.CargoImage
            });

        dbContext.ChangeTracker.Clear();

        await service.RemoveAsync(publisherId, freightId, attachmentId);

        dbContext.ChangeTracker.Clear();

        Assert.AreEqual(
            0,
            await dbContext.FreightAttachments.CountAsync(
                x => x.FreightId == freightId));

        // 只解除关联，文件记录保留。
        Assert.AreEqual(
            1,
            await dbContext.FileRecords.CountAsync(x => x.Id == fileId));
    }

    [TestMethod]
    public async Task GetList_ShouldReturnAttachmentsWithFileMetadata()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId);

        var fileId = await FreightTestHelper.CreateFileAsync(
            dbContext,
            publisherId);

        dbContext.ChangeTracker.Clear();

        await service.AddAsync(
            publisherId,
            freightId,
            new AddFreightAttachmentRequest
            {
                FileId = fileId,
                AttachmentType = FreightAttachmentType.CargoImage
            });

        dbContext.ChangeTracker.Clear();

        var list = await service.GetListAsync(publisherId, freightId);

        Assert.AreEqual(1, list.Count);
        Assert.AreEqual(fileId, list[0].FileId);
        Assert.AreEqual("freight.jpg", list[0].OriginalFileName);
        Assert.AreEqual(1024, list[0].FileSize);
    }
}
