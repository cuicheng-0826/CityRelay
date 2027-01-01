using CityRelay.Application.Drivers.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Configs;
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
            RbacTestHelper.CreateAuditWriter(dbContext),
            new SystemConfigurationReader(dbContext));
    }

    private static async Task SeedManualAuditAsync(
        CityRelayDbContext dbContext,
        string configValue = "true")
    {
        var now = DateTime.UtcNow;

        dbContext.SystemConfigurations.Add(new SystemConfiguration
        {
            ConfigKey = SystemConfigurationReader.DriverProfileManualAuditKey,
            ConfigValue = configValue,
            ConfigGroup = "AUDIT",
            ConfigDescription = "司机档案人工审核开关",
            IsEnabled = true,
            CreatedAt = now,
            UpdatedAt = now
        });

        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();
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
        await SeedManualAuditAsync(dbContext);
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
        await SeedManualAuditAsync(dbContext);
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
        await SeedManualAuditAsync(dbContext);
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
        await SeedManualAuditAsync(dbContext);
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
        await SeedManualAuditAsync(dbContext);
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
        await SeedManualAuditAsync(dbContext);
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

    [TestMethod]
    public async Task Submit_WhenManualAuditDisabled_ShouldAutoApprove()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        // 默认状态：无配置行 → 自动审核通过。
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

        var driver = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);

        Assert.AreEqual(DriverAuditStatus.Approved, driver.AuditStatus);
        Assert.AreEqual(DriverAuditService.AutoApproveRemark, driver.LastAuditRemark);
        Assert.IsNull(driver.LastAuditedByUserId);
        Assert.IsNotNull(driver.LastAuditedAt);

        var records = await dbContext.DriverAuditRecords
            .Where(x => x.DriverId == driverId)
            .ToListAsync();

        Assert.AreEqual(1, records.Count);
        Assert.AreEqual(AuditActionType.Approved, records[0].AuditAction);
        Assert.AreEqual(
            DriverAuditStatus.NotSubmitted,
            records[0].PreviousAuditStatus);
        Assert.AreEqual(
            DriverAuditStatus.Approved,
            records[0].CurrentAuditStatus);
        Assert.AreEqual(DriverAuditService.AutoApproveRemark, records[0].AuditRemark);
        Assert.AreEqual(ownerUserId, records[0].OperatorUserId);
        Assert.AreEqual(AuditOperatorType.NormalUser, records[0].OperatorType);
    }

    [TestMethod]
    public async Task Resubmit_WhenManualAuditDisabled_ShouldAutoApprove()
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
        var driverId = await CreateDriverAsync(
            dbContext,
            ownerUserId,
            DriverAuditStatus.Rejected);

        await service.SubmitAsync(
            ownerUserId,
            driverId,
            new SubmitDriverAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, driverId)
            });

        dbContext.ChangeTracker.Clear();

        var driver = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);

        Assert.AreEqual(DriverAuditStatus.Approved, driver.AuditStatus);
        Assert.AreEqual(DriverAuditService.AutoApproveRemark, driver.LastAuditRemark);

        var records = await dbContext.DriverAuditRecords
            .Where(x => x.DriverId == driverId)
            .ToListAsync();

        Assert.AreEqual(1, records.Count);
        Assert.AreEqual(
            DriverAuditStatus.Rejected,
            records[0].PreviousAuditStatus);
        Assert.AreEqual(
            DriverAuditStatus.Approved,
            records[0].CurrentAuditStatus);
    }

    [TestMethod]
    public async Task GetToggleState_ShouldReflectConfiguration()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        // 默认：无配置 → 人工审核关闭。
        var state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);

        // 配置为 true → 人工审核开启。
        await SeedManualAuditAsync(dbContext, "true");
        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsTrue(state.ManualAuditEnabled);

        // 配置值非法 → 按默认关闭处理。
        var config = await dbContext.SystemConfigurations.SingleAsync();
        config.ConfigValue = "abc";
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);

        // 配置禁用 → 按默认关闭处理。
        config.IsEnabled = false;
        config.ConfigValue = "true";
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);
    }

    [TestMethod]
    public async Task AutoApprovePending_ShouldApproveAllAndWriteAuditLog()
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
        var thirdOwnerUserId = await CreateUserAsync(dbContext, "第三司机");
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        var pendingDriverId = await CreateDriverAsync(
            dbContext,
            ownerUserId,
            DriverAuditStatus.Pending);
        var anotherPendingDriverId = await CreateDriverAsync(
            dbContext,
            otherOwnerUserId,
            DriverAuditStatus.Pending);

        // 已注销的待审核档案不参与自动通过。
        var cancelledDriverId = await CreateDriverAsync(
            dbContext,
            thirdOwnerUserId,
            DriverAuditStatus.Pending);
        await dbContext.Drivers
            .Where(x => x.Id == cancelledDriverId)
            .ExecuteUpdateAsync(x => x.SetProperty(
                d => d.DriverStatus,
                DriverStatus.Cancelled));
        dbContext.ChangeTracker.Clear();

        var result = await service.AutoApprovePendingAsync(auditorUserId);

        Assert.AreEqual(2, result.ApprovedCount);

        dbContext.ChangeTracker.Clear();

        var approvedDrivers = await dbContext.Drivers
            .Where(x => x.Id == pendingDriverId
                || x.Id == anotherPendingDriverId)
            .ToListAsync();

        Assert.IsTrue(approvedDrivers.All(
            x => x.AuditStatus == DriverAuditStatus.Approved
            && x.LastAuditRemark == DriverAuditService.AutoApproveRemark
            && x.LastAuditedByUserId == null));

        var records = await dbContext.DriverAuditRecords
            .Where(x => x.DriverId == pendingDriverId
                || x.DriverId == anotherPendingDriverId)
            .ToListAsync();

        Assert.AreEqual(2, records.Count);
        Assert.IsTrue(records.All(
            x => x.AuditAction == AuditActionType.Approved
            && x.PreviousAuditStatus == DriverAuditStatus.Pending
            && x.OperatorType == AuditOperatorType.PlatformAdmin
            && x.OperatorUserId == auditorUserId));

        var cancelledDriver = await dbContext.Drivers.SingleAsync(
            x => x.Id == cancelledDriverId);

        Assert.AreEqual(DriverAuditStatus.Pending, cancelledDriver.AuditStatus);

        var auditLog = await dbContext.AuditLogs
            .SingleAsync(x => x.ActionCode
                == AuditLogCodes.Actions.DriverAuditAutoApprove);

        Assert.AreEqual(AuditActionResult.Success, auditLog.ActionResult);
        Assert.AreEqual(auditorUserId, auditLog.ActorUserId);
        StringAssert.Contains(auditLog.ActionSummary, "2");
    }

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
        await SeedManualAuditAsync(dbContext, "true");
        var service = CreateService(dbContext);

        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.AutoApprovePendingAsync(auditorUserId));

        Assert.AreEqual(
            0,
            await dbContext.DriverAuditRecords.CountAsync());
    }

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
        await CreateDriverAsync(
            dbContext,
            ownerUserId,
            DriverAuditStatus.Pending);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.AutoApprovePendingAsync(normalUserId));

        dbContext.ChangeTracker.Clear();

        var failureAudit = await dbContext.AuditLogs
            .SingleAsync(x => x.ActionCode
                == AuditLogCodes.Actions.AccessDenied);

        Assert.AreEqual(AuditActionResult.Failure, failureAudit.ActionResult);
        Assert.AreEqual(normalUserId, failureAudit.ActorUserId);
        StringAssert.Contains(failureAudit.ActionSummary, "DRIVER_AUDIT");

        Assert.AreEqual(
            0,
            await dbContext.DriverAuditRecords.CountAsync());
    }
}
