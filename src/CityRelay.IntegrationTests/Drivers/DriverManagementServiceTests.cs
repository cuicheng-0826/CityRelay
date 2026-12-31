using CityRelay.Application.Drivers.Models;
using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Drivers;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Drivers;

/// <summary>
/// 司机档案管理服务集成测试（DB04）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class DriverManagementServiceTests
{
    private static DriverManagementService CreateService(
        CityRelayDbContext dbContext)
    {
        return new DriverManagementService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext));
    }

    private static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname = "司机档案测试用户",
        UserStatus userStatus = UserStatus.Normal)
    {
        var now = DateTime.UtcNow;

        var user = new User
        {
            UserNo = Guid.NewGuid().ToString("N"),
            Nickname = nickname,
            UserStatus = userStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        return user.Id;
    }

    private static async Task<byte[]> GetRowVersionAsync(
        CityRelayDbContext dbContext,
        long driverId)
    {
        return await dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.Id == driverId)
            .Select(x => x.RowVersion)
            .SingleAsync();
    }

    [TestMethod]
    public async Task Create_ShouldCreateDriverWithNormalAndNotSubmittedStatus()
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

        var driverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        var driver = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);

        Assert.AreEqual(userId, driver.UserId);
        Assert.AreEqual("张三", driver.DriverName);
        Assert.AreEqual(DriverStatus.Normal, driver.DriverStatus);
        Assert.AreEqual(DriverAuditStatus.NotSubmitted, driver.AuditStatus);
        Assert.IsFalse(string.IsNullOrWhiteSpace(driver.DriverNo));
        Assert.IsTrue(driver.DriverNo.Length <= 32);
    }

    [TestMethod]
    public async Task Create_WhenDriverAlreadyExists_ShouldThrowInvalidOperationException()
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

        await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.CreateAsync(
                userId,
                new CreateDriverRequest { DriverName = "李四" }));

        dbContext.ChangeTracker.Clear();

        Assert.AreEqual(
            1,
            await dbContext.Drivers.CountAsync(x => x.UserId == userId));
    }

    [TestMethod]
    public async Task Create_WhenUserDisabled_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(
            dbContext,
            "已禁用用户",
            UserStatus.Disabled);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.CreateAsync(
                userId,
                new CreateDriverRequest { DriverName = "张三" }));
    }

    [TestMethod]
    public async Task Create_WithEmptyName_ShouldThrowArgumentException()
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

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.CreateAsync(
                userId,
                new CreateDriverRequest { DriverName = "   " }));
    }

    [TestMethod]
    public async Task Update_ShouldResetAuditStatusAndClearAuditTrace()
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

        var driverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        // 模拟档案已审核通过且带审核痕迹。
        var driver = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);

        driver.AuditStatus = DriverAuditStatus.Approved;
        driver.LastAuditRemark = "资料齐全";
        driver.LastAuditedByUserId = userId;
        driver.LastAuditedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        await service.UpdateAsync(
            userId,
            driverId,
            new UpdateDriverRequest
            {
                DriverName = "张三丰",
                RowVersion = await GetRowVersionAsync(dbContext, driverId)
            });

        dbContext.ChangeTracker.Clear();

        var updated = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);

        Assert.AreEqual("张三丰", updated.DriverName);
        Assert.AreEqual(DriverAuditStatus.NotSubmitted, updated.AuditStatus);
        Assert.IsNull(updated.LastAuditRemark);
        Assert.IsNull(updated.LastAuditedByUserId);
        Assert.IsNull(updated.LastAuditedAt);
    }

    [TestMethod]
    public async Task Update_ByNonOwner_ShouldThrowKeyNotFoundException()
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
        var otherUserId = await CreateUserAsync(dbContext, "他人");

        var driverId = await service.CreateAsync(
            ownerUserId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetRowVersionAsync(dbContext, driverId);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(() =>
            service.UpdateAsync(
                otherUserId,
                driverId,
                new UpdateDriverRequest
                {
                    DriverName = "冒名",
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task ChangeStatus_ToCancelled_ShouldUpdateStatus()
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

        var driverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        await service.ChangeStatusAsync(
            userId,
            driverId,
            DriverStatus.Cancelled,
            await GetRowVersionAsync(dbContext, driverId));

        dbContext.ChangeTracker.Clear();

        var driver = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);

        Assert.AreEqual(DriverStatus.Cancelled, driver.DriverStatus);
    }

    [TestMethod]
    public async Task ChangeStatus_WhenAlreadyCancelled_ShouldThrowInvalidOperationException()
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

        var driverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        await service.ChangeStatusAsync(
            userId,
            driverId,
            DriverStatus.Cancelled,
            await GetRowVersionAsync(dbContext, driverId));

        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetRowVersionAsync(dbContext, driverId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ChangeStatusAsync(
                userId,
                driverId,
                DriverStatus.Normal,
                rowVersion));
    }

    [TestMethod]
    public async Task ChangeStatus_ToDisabled_ShouldThrowInvalidOperationException()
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

        var driverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetRowVersionAsync(dbContext, driverId);

        // 用户侧自助入口不允许禁用，禁用属于平台侧动作。
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ChangeStatusAsync(
                userId,
                driverId,
                DriverStatus.Disabled,
                rowVersion));

        dbContext.ChangeTracker.Clear();

        var driver = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);

        Assert.AreEqual(DriverStatus.Normal, driver.DriverStatus);
    }

    [TestMethod]
    public async Task ChangeStatus_ToNormal_ShouldThrowInvalidOperationException()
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

        var driverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        // 构造已禁用档案，验证恢复正常状态同样是平台侧动作。
        var driver = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);
        driver.DriverStatus = DriverStatus.Disabled;
        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetRowVersionAsync(dbContext, driverId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ChangeStatusAsync(
                userId,
                driverId,
                DriverStatus.Normal,
                rowVersion));

        dbContext.ChangeTracker.Clear();

        var reloaded = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);

        Assert.AreEqual(DriverStatus.Disabled, reloaded.DriverStatus);
    }

    [TestMethod]
    public async Task ChangeStatus_WithStaleRowVersion_ShouldThrowConcurrencyException()
    {        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);

        var driverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        var staleRowVersion = await GetRowVersionAsync(dbContext, driverId);

        // 用独立上下文抬高 RowVersion，但不改变业务状态。
        await using (var otherContext = testDb.CreateDbContext())
        {
            var otherDriver = await otherContext.Drivers
                .SingleAsync(x => x.Id == driverId);

            otherDriver.UpdatedAt = DateTime.UtcNow;

            await otherContext.SaveChangesAsync();
        }

        await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(() =>
            service.ChangeStatusAsync(
                userId,
                driverId,
                DriverStatus.Cancelled,
                staleRowVersion));
    }

    [TestMethod]
    public async Task Create_WhenDriverCancelled_ShouldCreateNewProfileAndKeepHistory()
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

        var oldDriverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        await service.ChangeStatusAsync(
            userId,
            oldDriverId,
            DriverStatus.Cancelled,
            await GetRowVersionAsync(dbContext, oldDriverId));

        dbContext.ChangeTracker.Clear();

        // 注销后未重建时，当前档案为已注销档案。
        var cancelled = await service.GetByUserIdAsync(userId);

        Assert.IsNotNull(cancelled);
        Assert.AreEqual(oldDriverId, cancelled.Id);
        Assert.AreEqual(DriverStatus.Cancelled, cancelled.DriverStatus);

        var newDriverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "李四" });

        dbContext.ChangeTracker.Clear();

        Assert.AreNotEqual(oldDriverId, newDriverId);

        var drivers = await dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, drivers.Count);
        Assert.AreEqual(oldDriverId, drivers[0].Id);
        Assert.AreEqual("张三", drivers[0].DriverName);
        Assert.AreEqual(DriverStatus.Cancelled, drivers[0].DriverStatus);
        Assert.AreEqual(newDriverId, drivers[1].Id);
        Assert.AreEqual("李四", drivers[1].DriverName);
        Assert.AreEqual(DriverStatus.Normal, drivers[1].DriverStatus);
        Assert.AreEqual(DriverAuditStatus.NotSubmitted, drivers[1].AuditStatus);
        Assert.AreNotEqual(drivers[0].DriverNo, drivers[1].DriverNo);

        // 重建后当前档案返回新档案。
        var current = await service.GetByUserIdAsync(userId);

        Assert.IsNotNull(current);
        Assert.AreEqual(newDriverId, current.Id);
        Assert.AreEqual(DriverStatus.Normal, current.DriverStatus);
    }

    [TestMethod]
    public async Task Create_WhenDriverDisabled_ShouldThrowInvalidOperationException()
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

        var driverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        await dbContext.Drivers
            .Where(x => x.Id == driverId)
            .ExecuteUpdateAsync(x => x.SetProperty(
                d => d.DriverStatus,
                DriverStatus.Disabled));

        dbContext.ChangeTracker.Clear();

        // 禁用档案仍属未注销，不能重新建立。
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.CreateAsync(
                userId,
                new CreateDriverRequest { DriverName = "李四" }));

        dbContext.ChangeTracker.Clear();

        Assert.AreEqual(
            1,
            await dbContext.Drivers.CountAsync(x => x.UserId == userId));
    }

    [TestMethod]
    public async Task Create_AfterMultipleCancellations_ShouldKeepAllHistoricalProfiles()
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

        var firstDriverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        await service.ChangeStatusAsync(
            userId,
            firstDriverId,
            DriverStatus.Cancelled,
            await GetRowVersionAsync(dbContext, firstDriverId));

        dbContext.ChangeTracker.Clear();

        var secondDriverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "李四" });

        dbContext.ChangeTracker.Clear();

        await service.ChangeStatusAsync(
            userId,
            secondDriverId,
            DriverStatus.Cancelled,
            await GetRowVersionAsync(dbContext, secondDriverId));

        dbContext.ChangeTracker.Clear();

        var thirdDriverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "王五" });

        dbContext.ChangeTracker.Clear();

        var drivers = await dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(3, drivers.Count);
        Assert.AreEqual(3, drivers.Select(x => x.Id).Distinct().Count());
        Assert.AreEqual(3, drivers.Select(x => x.DriverNo).Distinct().Count());
        Assert.AreEqual(DriverStatus.Cancelled, drivers[0].DriverStatus);
        Assert.AreEqual(DriverStatus.Cancelled, drivers[1].DriverStatus);
        Assert.AreEqual(thirdDriverId, drivers[2].Id);
        Assert.AreEqual(DriverStatus.Normal, drivers[2].DriverStatus);
    }

    [TestMethod]
    public async Task Create_WhenAnotherActiveDriverExists_ShouldBeBlockedByFilteredUniqueIndex()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;

        var userId = await CreateUserAsync(dbContext);
        var now = DateTime.UtcNow;

        // 绕过服务层直接写入两条未注销档案，验证过滤唯一索引兜底。
        dbContext.Drivers.Add(new Driver
        {
            DriverNo = Guid.NewGuid().ToString("N"),
            UserId = userId,
            DriverName = "张三",
            DriverStatus = DriverStatus.Normal,
            AuditStatus = DriverAuditStatus.NotSubmitted,
            CreatedAt = now,
            UpdatedAt = now
        });

        dbContext.Drivers.Add(new Driver
        {
            DriverNo = Guid.NewGuid().ToString("N"),
            UserId = userId,
            DriverName = "李四",
            DriverStatus = DriverStatus.Normal,
            AuditStatus = DriverAuditStatus.NotSubmitted,
            CreatedAt = now,
            UpdatedAt = now
        });

        await Assert.ThrowsExceptionAsync<DbUpdateException>(() =>
            dbContext.SaveChangesAsync());
    }

    [TestMethod]
    public async Task GetByUserIdAsync_ShouldReturnOwnDriverOnly()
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

        await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        var result = await service.GetByUserIdAsync(userId);

        Assert.IsNotNull(result);
        Assert.AreEqual("张三", result.DriverName);

        Assert.IsNull(await service.GetByUserIdAsync(otherUserId));
    }

    [TestMethod]
    public async Task GetListByUserIdAsync_ShouldReturnAllProfilesLatestFirst()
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

        var oldDriverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        await service.ChangeStatusAsync(
            userId,
            oldDriverId,
            DriverStatus.Cancelled,
            await GetRowVersionAsync(dbContext, oldDriverId));

        dbContext.ChangeTracker.Clear();

        var newDriverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "李四" });

        dbContext.ChangeTracker.Clear();

        var result = await service.GetListByUserIdAsync(userId);

        // 含已注销历史档案，最新档案在前。
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(newDriverId, result[0].Id);
        Assert.AreEqual("李四", result[0].DriverName);
        Assert.AreEqual(DriverStatus.Normal, result[0].DriverStatus);
        Assert.AreEqual(oldDriverId, result[1].Id);
        Assert.AreEqual("张三", result[1].DriverName);
        Assert.AreEqual(DriverStatus.Cancelled, result[1].DriverStatus);
        Assert.AreNotEqual(result[0].DriverNo, result[1].DriverNo);
    }

    [TestMethod]
    public async Task GetListByUserIdAsync_ShouldReturnOnlyOwnProfiles()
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

        // 无档案用户返回空列表。
        Assert.AreEqual(0, (await service.GetListByUserIdAsync(userId)).Count);

        var driverId = await service.CreateAsync(
            userId,
            new CreateDriverRequest { DriverName = "张三" });

        await service.CreateAsync(
            otherUserId,
            new CreateDriverRequest { DriverName = "王五" });

        dbContext.ChangeTracker.Clear();

        var result = await service.GetListByUserIdAsync(userId);

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(driverId, result[0].Id);
        Assert.AreEqual(userId, result[0].UserId);

        var otherResult = await service.GetListByUserIdAsync(otherUserId);

        Assert.AreEqual(1, otherResult.Count);
        Assert.AreEqual("王五", otherResult[0].DriverName);
    }
}
