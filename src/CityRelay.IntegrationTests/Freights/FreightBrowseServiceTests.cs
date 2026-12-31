using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Freights;
using CityRelay.Infrastructure.Services.Quotations;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Freights;

/// <summary>
/// 货源浏览与可见性服务集成测试（DB06）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class FreightBrowseServiceTests
{
    private static FreightBrowseService CreateService(
        CityRelayDbContext dbContext)
    {
        var cryptoService = new SecurityCryptoService(
            Options.Create(new SecurityOptions()));

        return new FreightBrowseService(dbContext, cryptoService);
    }

    [TestMethod]
    public async Task Browse_ShouldReturnOnlyRecruitingApprovedAndNotExpired()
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
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "司机用户");

        // 符合条件。
        await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            publishedAt: DateTime.UtcNow);

        // 草稿，不符合。
        await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Draft,
            auditStatus: FreightAuditStatus.NotSubmitted);

        // 已过期，不符合。
        await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            publishedAt: DateTime.UtcNow,
            expiresAt: DateTime.UtcNow.AddMinutes(-1));

        dbContext.ChangeTracker.Clear();

        var page = await service.BrowseAsync(
            driverUserId,
            new BrowseFreightQuery());

        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(1, page.Items.Count);
    }

    [TestMethod]
    public async Task Browse_WhenAssignedDriversOnly_ShouldOnlyReturnForAssignedDriver()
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
        var assignedDriverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "指定司机");
        var otherDriverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "其他司机");

        var assignedDriverId = await FreightTestHelper.CreateDriverAsync(
            dbContext,
            assignedDriverUserId);

        await FreightTestHelper.CreateDriverAsync(
            dbContext,
            otherDriverUserId);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            visibilityType:
                FreightVisibilityType.AssignedDriversOnly,
            publishedAt: DateTime.UtcNow);

        dbContext.FreightTargets.Add(new Domain.Entities.Freights.FreightTarget
        {
            FreightId = freightId,
            TargetDriverId = assignedDriverId,
            CreatedByUserId = publisherId,
            CreatedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        var assignedPage = await service.BrowseAsync(
            assignedDriverUserId,
            new BrowseFreightQuery());

        Assert.AreEqual(1, assignedPage.TotalCount);

        var otherPage = await service.BrowseAsync(
            otherDriverUserId,
            new BrowseFreightQuery());

        Assert.AreEqual(0, otherPage.TotalCount);
    }

    [TestMethod]
    public async Task Browse_WhenPublicWithPriority_ShouldPlaceAssignedFreightFirst()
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
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "司机用户");

        var driverId = await FreightTestHelper.CreateDriverAsync(
            dbContext,
            driverUserId);

        // 普通公开货源先创建。
        await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            publishedAt: DateTime.UtcNow);

        var priorityFreightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            visibilityType:
                FreightVisibilityType.PublicWithAssignedDriversPriority,
            publishedAt: DateTime.UtcNow.AddSeconds(1));

        dbContext.FreightTargets.Add(new Domain.Entities.Freights.FreightTarget
        {
            FreightId = priorityFreightId,
            TargetDriverId = driverId,
            CreatedByUserId = publisherId,
            CreatedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        var page = await service.BrowseAsync(
            driverUserId,
            new BrowseFreightQuery());

        Assert.AreEqual(2, page.TotalCount);
        Assert.AreEqual(priorityFreightId, page.Items[0].Id);
        Assert.IsTrue(page.Items[0].IsAssignedDriver);
        Assert.IsFalse(page.Items[1].IsAssignedDriver);
    }

    [TestMethod]
    public async Task GetDetail_AsPublisher_ShouldReturnAllSensitiveFields()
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

        var managementService = new FreightManagementService(
            dbContext,
            new SecurityCryptoService(Options.Create(new SecurityOptions())),
            new QuotationRecordWriter(dbContext));

        var freightId = await managementService.CreateAsync(
            publisherId,
            FreightTestHelper.CreateRequest(
                originAddress: "上海市浦东新区世纪大道100号",
                loadingContactPhone: "13800001234"));

        dbContext.ChangeTracker.Clear();

        var detail = await service.GetDetailAsync(publisherId, freightId);

        Assert.IsNotNull(detail);
        Assert.AreEqual("上海市浦东新区世纪大道100号", detail.OriginAddress);
        Assert.AreEqual("目的地仓库", detail.DestinationAddress);
        Assert.AreEqual("13800001234", detail.LoadingContactPhone);
        Assert.AreEqual("13900000001", detail.UnloadingContactPhone);
    }

    [TestMethod]
    public async Task GetDetail_AsDriver_ShouldHideDestinationSensitiveFields()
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
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "司机用户");

        var managementService = new FreightManagementService(
            dbContext,
            new SecurityCryptoService(Options.Create(new SecurityOptions())),
            new QuotationRecordWriter(dbContext));

        var freightId = await managementService.CreateAsync(
            publisherId,
            FreightTestHelper.CreateRequest(
                originAddress: "上海市浦东新区世纪大道100号",
                loadingContactPhone: "13800001234"));

        // 变为招募中且审核通过。
        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        freight.FreightStatus = FreightStatus.Recruiting;
        freight.AuditStatus = FreightAuditStatus.Approved;
        freight.PublishedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        var detail = await service.GetDetailAsync(driverUserId, freightId);

        Assert.IsNotNull(detail);
        Assert.AreEqual("上海市浦东新区世纪大道100号", detail.OriginAddress);
        Assert.AreEqual("13800001234", detail.LoadingContactPhone);

        // 终点地址与卸货电话不向司机展示。
        Assert.IsNull(detail.DestinationAddress);
        Assert.IsNull(detail.UnloadingContactPhone);
        Assert.IsNull(detail.UnloadingContactName);
    }

    [TestMethod]
    public async Task GetDetail_AsDriver_WhenNotVisible_ShouldReturnNull()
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
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "司机用户");

        // 仍是草稿，司机不可见。
        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Draft,
            auditStatus: FreightAuditStatus.NotSubmitted);

        dbContext.ChangeTracker.Clear();

        var detail = await service.GetDetailAsync(driverUserId, freightId);

        Assert.IsNull(detail);
    }

    [TestMethod]
    public async Task GetDetail_AsDriver_WhenAssignedOnlyNotInList_ShouldReturnNull()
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
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "其他司机");

        await FreightTestHelper.CreateDriverAsync(
            dbContext,
            driverUserId);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            visibilityType:
                FreightVisibilityType.AssignedDriversOnly,
            publishedAt: DateTime.UtcNow);

        dbContext.ChangeTracker.Clear();

        var detail = await service.GetDetailAsync(driverUserId, freightId);

        Assert.IsNull(detail);
    }

    [TestMethod]
    public async Task Browse_WhenDriverReregistered_ShouldNotSeeOldAssignedFreight()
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
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "指定司机");
        var oldDriverId = await FreightTestHelper.CreateDriverAsync(
            dbContext,
            driverUserId);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            visibilityType: FreightVisibilityType.AssignedDriversOnly,
            publishedAt: DateTime.UtcNow);

        dbContext.FreightTargets.Add(
            new Domain.Entities.Freights.FreightTarget
            {
                FreightId = freightId,
                TargetDriverId = oldDriverId,
                CreatedByUserId = publisherId,
                CreatedAt = DateTime.UtcNow
            });

        await dbContext.SaveChangesAsync();

        // 旧档案注销后重新建立新档案，旧定向名单不继承到新档案。
        await dbContext.Drivers
            .Where(x => x.Id == oldDriverId)
            .ExecuteUpdateAsync(x => x.SetProperty(
                d => d.DriverStatus,
                DriverStatus.Cancelled));

        await FreightTestHelper.CreateDriverAsync(
            dbContext,
            driverUserId,
            DriverStatus.Normal,
            DriverAuditStatus.NotSubmitted);

        dbContext.ChangeTracker.Clear();

        var page = await service.BrowseAsync(
            driverUserId,
            new BrowseFreightQuery());

        Assert.AreEqual(0, page.TotalCount);
        Assert.AreEqual(0, page.Items.Count);
        Assert.IsNull(await service.GetDetailAsync(driverUserId, freightId));
    }
}
