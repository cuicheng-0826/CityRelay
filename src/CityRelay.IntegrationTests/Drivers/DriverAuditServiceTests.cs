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
/// 司机资料审核服务集成测试（DB04）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class DriverAuditServiceTests
{
    private static DriverAuditService CreateService(
        CityRelayDbContext dbContext)
    {
        return new DriverAuditService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext));
    }

    private static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname = "司机审核测试用户",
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

    private static async Task<long> CreateDriverAsync(
        CityRelayDbContext dbContext,
        long userId,
        DriverAuditStatus auditStatus = DriverAuditStatus.NotSubmitted)
    {
        var now = DateTime.UtcNow;

        var driver = new Domain.Entities.Drivers.Driver
        {
            DriverNo = Guid.NewGuid().ToString("N"),
            UserId = userId,
            DriverName = "张三",
            DriverStatus = DriverStatus.Normal,
            AuditStatus = auditStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Drivers.Add(driver);
        await dbContext.SaveChangesAsync();

        return driver.Id;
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
    public async Task Submit_ThenApprove_ShouldUpdateDriverAndWriteHistory()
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
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        // 提交审核。
        await service.SubmitAsync(
            ownerUserId,
            driverId,
            new SubmitDriverAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, driverId)
            });

        dbContext.ChangeTracker.Clear();

        var driver = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);

        Assert.AreEqual(DriverAuditStatus.Pending, driver.AuditStatus);

        var submitRecords = await dbContext.DriverAuditRecords
            .Where(x => x.DriverId == driverId)
            .ToListAsync();

        Assert.AreEqual(1, submitRecords.Count);
        Assert.AreEqual(AuditActionType.Submitted, submitRecords[0].AuditAction);
        Assert.AreEqual(
            DriverAuditStatus.NotSubmitted,
            submitRecords[0].PreviousAuditStatus);
        Assert.AreEqual(
            DriverAuditStatus.Pending,
            submitRecords[0].CurrentAuditStatus);
        Assert.AreEqual(
            AuditOperatorType.NormalUser,
            submitRecords[0].OperatorType);
        Assert.AreEqual(ownerUserId, submitRecords[0].OperatorUserId);

        // 审核通过。
        dbContext.ChangeTracker.Clear();

        await service.ApproveAsync(
            auditorUserId,
            driverId,
            new ReviewDriverRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, driverId),
                AuditRemark = "资料齐全"
            });

        dbContext.ChangeTracker.Clear();

        driver = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);

        Assert.AreEqual(DriverAuditStatus.Approved, driver.AuditStatus);
        Assert.AreEqual(auditorUserId, driver.LastAuditedByUserId);
        Assert.IsNotNull(driver.LastAuditedAt);
        Assert.AreEqual("资料齐全", driver.LastAuditRemark);

        var allRecords = await dbContext.DriverAuditRecords
            .Where(x => x.DriverId == driverId)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, allRecords.Count);
        Assert.AreEqual(AuditActionType.Approved, allRecords[1].AuditAction);
        Assert.AreEqual(
            DriverAuditStatus.Pending,
            allRecords[1].PreviousAuditStatus);
        Assert.AreEqual(
            DriverAuditStatus.Approved,
            allRecords[1].CurrentAuditStatus);
        Assert.AreEqual(
            AuditOperatorType.PlatformAdmin,
            allRecords[1].OperatorType);
    }

    [TestMethod]
    public async Task Reject_ThenResubmit_ShouldRecordResubmittedAction()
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
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            driverId,
            new SubmitDriverAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, driverId)
            });

        dbContext.ChangeTracker.Clear();

        await service.RejectAsync(
            auditorUserId,
            driverId,
            new ReviewDriverRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, driverId),
                AuditRemark = "证件照片不清晰"
            });

        dbContext.ChangeTracker.Clear();

        var rejected = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);
        Assert.AreEqual(DriverAuditStatus.Rejected, rejected.AuditStatus);

        // 拒绝后重新提交。
        await service.SubmitAsync(
            ownerUserId,
            driverId,
            new SubmitDriverAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, driverId)
            });

        dbContext.ChangeTracker.Clear();

        var records = await dbContext.DriverAuditRecords
            .Where(x => x.DriverId == driverId)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(3, records.Count);
        Assert.AreEqual(AuditActionType.Rejected, records[1].AuditAction);
        Assert.AreEqual(AuditActionType.Resubmitted, records[2].AuditAction);
        Assert.AreEqual(
            DriverAuditStatus.Rejected,
            records[2].PreviousAuditStatus);

        var driver = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);
        Assert.AreEqual(DriverAuditStatus.Pending, driver.AuditStatus);
    }

    [TestMethod]
    public async Task Reject_WithoutRemark_ShouldThrowArgumentException()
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
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            driverId,
            new SubmitDriverAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, driverId)
            });

        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetRowVersionAsync(dbContext, driverId);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.RejectAsync(
                auditorUserId,
                driverId,
                new ReviewDriverRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task Submit_WhenAlreadyPending_ShouldThrowInvalidOperationException()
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
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            driverId,
            new SubmitDriverAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, driverId)
            });

        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetRowVersionAsync(dbContext, driverId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.SubmitAsync(
                ownerUserId,
                driverId,
                new SubmitDriverAuditRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task Approve_WhenNotPending_ShouldThrowInvalidOperationException()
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
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        var rowVersion = await GetRowVersionAsync(dbContext, driverId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ApproveAsync(
                auditorUserId,
                driverId,
                new ReviewDriverRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task Approve_WhenAuditorDisabled_ShouldThrowInvalidOperationException()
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
        var disabledAuditorId = await RbacTestHelper.CreateAuditorAsync(
            dbContext,
            "已禁用审核员",
            UserStatus.Disabled);
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            driverId,
            new SubmitDriverAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, driverId)
            });

        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetRowVersionAsync(dbContext, driverId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ApproveAsync(
                disabledAuditorId,
                driverId,
                new ReviewDriverRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task Submit_WithStaleRowVersion_ShouldThrowConcurrencyException()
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
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        var staleRowVersion = await GetRowVersionAsync(dbContext, driverId);

        // 用独立上下文抬高 RowVersion，但不改变审核状态。
        await using (var otherContext = testDb.CreateDbContext())
        {
            var otherDriver = await otherContext.Drivers
                .SingleAsync(x => x.Id == driverId);

            otherDriver.UpdatedAt = DateTime.UtcNow;

            await otherContext.SaveChangesAsync();
        }

        await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(() =>
            service.SubmitAsync(
                ownerUserId,
                driverId,
                new SubmitDriverAuditRequest { RowVersion = staleRowVersion }));
    }

    [TestMethod]
    public async Task Submit_ByNonOwner_ShouldThrowKeyNotFoundException()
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
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        var rowVersion = await GetRowVersionAsync(dbContext, driverId);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(() =>
            service.SubmitAsync(
                otherUserId,
                driverId,
                new SubmitDriverAuditRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task GetPendingPage_ShouldOnlyReturnPendingDrivers()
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

        var pendingDriverId = await CreateDriverAsync(dbContext, ownerUserId);

        // 同一用户只能有一份司机主资料，
        // 因此未提交的司机必须属于另一名用户。
        var notSubmittedDriverId =
            await CreateDriverAsync(dbContext, otherOwnerUserId);

        await service.SubmitAsync(
            ownerUserId,
            pendingDriverId,
            new SubmitDriverAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, pendingDriverId)
            });

        dbContext.ChangeTracker.Clear();

        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        var page = await service.GetPendingPageAsync(auditorUserId, 1, 10);

        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(1, page.Items.Count);
        Assert.AreEqual(pendingDriverId, page.Items[0].Id);
        Assert.AreNotEqual(notSubmittedDriverId, page.Items[0].Id);
    }

    [TestMethod]
    public async Task GetPendingPage_WhenDriverCancelled_ShouldExcludeAndRejectReview()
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
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            driverId,
            new SubmitDriverAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, driverId)
            });

        dbContext.ChangeTracker.Clear();

        await dbContext.Drivers
            .Where(x => x.Id == driverId)
            .ExecuteUpdateAsync(x => x.SetProperty(
                d => d.DriverStatus,
                DriverStatus.Cancelled));

        dbContext.ChangeTracker.Clear();

        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        var page = await service.GetPendingPageAsync(auditorUserId, 1, 10);

        Assert.AreEqual(0, page.TotalCount);

        var rowVersion = await GetRowVersionAsync(dbContext, driverId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ApproveAsync(
                auditorUserId,
                driverId,
                new ReviewDriverRequest
                {
                    RowVersion = rowVersion,
                    AuditRemark = "通过"
                }));
    }

    [TestMethod]
    public async Task GetHistory_ByNonOwner_ShouldReturnNull()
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
        var driverId = await CreateDriverAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            driverId,
            new SubmitDriverAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, driverId)
            });

        dbContext.ChangeTracker.Clear();

        Assert.IsNull(
            await service.GetHistoryAsync(otherUserId, driverId));

        var history = await service.GetHistoryAsync(ownerUserId, driverId);

        Assert.IsNotNull(history);
        Assert.AreEqual(1, history.Items.Count);
    }
}
