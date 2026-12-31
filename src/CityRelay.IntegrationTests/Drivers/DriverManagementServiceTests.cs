using CityRelay.Application.Drivers.Models;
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
}
