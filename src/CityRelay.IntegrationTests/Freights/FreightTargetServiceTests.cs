using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Freights;

/// <summary>
/// 货源指定司机名单服务集成测试（DB06）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class FreightTargetServiceTests
{
    private static FreightTargetService CreateService(
        CityRelayDbContext dbContext)
    {
        return new FreightTargetService(dbContext);
    }

    [TestMethod]
    public async Task Add_ShouldCreateTarget()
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

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            visibilityType:
                FreightVisibilityType.AssignedDriversOnly);

        dbContext.ChangeTracker.Clear();

        var targetId = await service.AddAsync(
            publisherId,
            freightId,
            new AddFreightTargetRequest { TargetDriverId = driverId });

        dbContext.ChangeTracker.Clear();

        var target = await dbContext.FreightTargets
            .SingleAsync(x => x.Id == targetId);

        Assert.AreEqual(freightId, target.FreightId);
        Assert.AreEqual(driverId, target.TargetDriverId);
        Assert.AreEqual(publisherId, target.CreatedByUserId);
    }

    [TestMethod]
    public async Task Add_WhenVisibilityIsPublic_ShouldThrowInvalidOperationException()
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

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            visibilityType: FreightVisibilityType.Public);

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.AddAsync(
                publisherId,
                freightId,
                new AddFreightTargetRequest { TargetDriverId = driverId }));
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
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "司机用户");

        var driverId = await FreightTestHelper.CreateDriverAsync(
            dbContext,
            driverUserId);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            visibilityType:
                FreightVisibilityType.AssignedDriversOnly);

        dbContext.ChangeTracker.Clear();

        await service.AddAsync(
            publisherId,
            freightId,
            new AddFreightTargetRequest { TargetDriverId = driverId });

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.AddAsync(
                publisherId,
                freightId,
                new AddFreightTargetRequest { TargetDriverId = driverId }));
    }

    [TestMethod]
    public async Task Add_WhenDriverNotExists_ShouldThrowKeyNotFoundException()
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
            publisherId,
            visibilityType:
                FreightVisibilityType.AssignedDriversOnly);

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(() =>
            service.AddAsync(
                publisherId,
                freightId,
                new AddFreightTargetRequest { TargetDriverId = 999999 }));
    }

    [TestMethod]
    public async Task Add_WhenDriverCancelled_ShouldThrowInvalidOperationException()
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
            "已注销司机");

        var driverId = await FreightTestHelper.CreateDriverAsync(
            dbContext,
            driverUserId,
            driverStatus: DriverStatus.Cancelled);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            visibilityType:
                FreightVisibilityType.AssignedDriversOnly);

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.AddAsync(
                publisherId,
                freightId,
                new AddFreightTargetRequest { TargetDriverId = driverId }));
    }

    [TestMethod]
    public async Task Remove_ShouldDeleteTarget()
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

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            visibilityType:
                FreightVisibilityType.AssignedDriversOnly);

        dbContext.ChangeTracker.Clear();

        await service.AddAsync(
            publisherId,
            freightId,
            new AddFreightTargetRequest { TargetDriverId = driverId });

        dbContext.ChangeTracker.Clear();

        await service.RemoveAsync(
            publisherId,
            freightId,
            new RemoveFreightTargetRequest { TargetDriverId = driverId });

        dbContext.ChangeTracker.Clear();

        Assert.AreEqual(
            0,
            await dbContext.FreightTargets.CountAsync(
                x => x.FreightId == freightId));
    }

    [TestMethod]
    public async Task GetList_ByNonOwner_ShouldReturnEmpty()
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

        dbContext.ChangeTracker.Clear();

        var list = await service.GetListAsync(otherUserId, freightId);

        Assert.AreEqual(0, list.Count);
    }
}
