using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Freights;

/// <summary>
/// 货源资料审核服务集成测试（DB06）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class FreightAuditServiceTests
{
    private static FreightAuditService CreateService(
        CityRelayDbContext dbContext)
    {
        return new FreightAuditService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext));
    }

    [TestMethod]
    public async Task Submit_ShouldSetPendingAuditAndCreateAuditRecord()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            userId);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await service.SubmitAsync(
            userId,
            freightId,
            new SubmitFreightAuditRequest { RowVersion = rowVersion });

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(FreightAuditStatus.Pending, freight.AuditStatus);
        Assert.AreEqual(FreightStatus.PendingAudit, freight.FreightStatus);

        var record = await dbContext.FreightAuditRecords
            .SingleAsync(x => x.FreightId == freightId);

        Assert.AreEqual(AuditActionType.Submitted, record.AuditAction);
        Assert.AreEqual(AuditOperatorType.NormalUser, record.OperatorType);
        Assert.AreEqual(1, record.FreightVersion);
        Assert.AreEqual(
            FreightAuditStatus.NotSubmitted,
            record.PreviousAuditStatus);
        Assert.AreEqual(
            FreightAuditStatus.Pending,
            record.CurrentAuditStatus);
    }

    [TestMethod]
    public async Task Approve_ShouldSetRecruitingAndWritePublishedAt()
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
        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.PendingAudit,
            auditStatus: FreightAuditStatus.Pending);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await service.ApproveAsync(
            auditorId,
            freightId,
            new ReviewFreightRequest { RowVersion = rowVersion });

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(FreightAuditStatus.Approved, freight.AuditStatus);
        Assert.AreEqual(FreightStatus.Recruiting, freight.FreightStatus);
        Assert.IsNotNull(freight.PublishedAt);
        Assert.AreEqual(auditorId, freight.LastAuditedByUserId);

        var record = await dbContext.FreightAuditRecords
            .SingleAsync(x => x.FreightId == freightId);

        Assert.AreEqual(AuditActionType.Approved, record.AuditAction);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, record.OperatorType);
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

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext);
        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.PendingAudit,
            auditStatus: FreightAuditStatus.Pending);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.RejectAsync(
                auditorId,
                freightId,
                new ReviewFreightRequest { RowVersion = rowVersion }));
    }

    [TestMethod]
    public async Task Reject_ShouldRecordRemarkAndResetToRejected()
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
        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.PendingAudit,
            auditStatus: FreightAuditStatus.Pending);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await service.RejectAsync(
            auditorId,
            freightId,
            new ReviewFreightRequest
            {
                AuditRemark = "货物信息不完整",
                RowVersion = rowVersion
            });

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(FreightAuditStatus.Rejected, freight.AuditStatus);
        Assert.AreEqual(FreightStatus.Draft, freight.FreightStatus);
        Assert.AreEqual("货物信息不完整", freight.LastAuditRemark);

        var record = await dbContext.FreightAuditRecords
            .SingleAsync(x => x.FreightId == freightId);

        Assert.AreEqual(AuditActionType.Rejected, record.AuditAction);
        Assert.AreEqual("货物信息不完整", record.AuditRemark);
    }

    [TestMethod]
    public async Task Submit_AfterRejected_ShouldRecordResubmittedAction()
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
            freightStatus: FreightStatus.Draft,
            auditStatus: FreightAuditStatus.Rejected);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await service.SubmitAsync(
            publisherId,
            freightId,
            new SubmitFreightAuditRequest { RowVersion = rowVersion });

        dbContext.ChangeTracker.Clear();

        var record = await dbContext.FreightAuditRecords
            .SingleAsync(x => x.FreightId == freightId);

        Assert.AreEqual(AuditActionType.Resubmitted, record.AuditAction);
        Assert.AreEqual(
            FreightAuditStatus.Rejected,
            record.PreviousAuditStatus);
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

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext);
        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Draft,
            auditStatus: FreightAuditStatus.NotSubmitted);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ApproveAsync(
                auditorId,
                freightId,
                new ReviewFreightRequest { RowVersion = rowVersion }));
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

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext);
        var auditorId = await RbacTestHelper.CreateAuditorAsync(
            dbContext,
            "禁用审核员",
            UserStatus.Disabled);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.PendingAudit,
            auditStatus: FreightAuditStatus.Pending);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ApproveAsync(
                auditorId,
                freightId,
                new ReviewFreightRequest { RowVersion = rowVersion }));

        dbContext.ChangeTracker.Clear();

        Assert.AreEqual(
            0,
            await dbContext.FreightAuditRecords.CountAsync(
                x => x.FreightId == freightId));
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

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext);
        var otherUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "他人");

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(() =>
            service.SubmitAsync(
                otherUserId,
                freightId,
                new SubmitFreightAuditRequest { RowVersion = rowVersion }));
    }

    [TestMethod]
    public async Task Submit_WhenAssignedDriversOnlyWithoutTarget_ShouldThrowInvalidOperationException()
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

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.SubmitAsync(
                publisherId,
                freightId,
                new SubmitFreightAuditRequest { RowVersion = rowVersion }));
    }

    [TestMethod]
    public async Task GetPendingAudits_ShouldReturnOnlyPendingFreights()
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

        await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.PendingAudit,
            auditStatus: FreightAuditStatus.Pending);

        await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved);

        dbContext.ChangeTracker.Clear();

        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        var page = await service.GetPendingAuditsAsync(auditorId, 1, 20);

        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(1, page.Items.Count);
        Assert.AreEqual(
            FreightAuditStatus.Pending,
            page.Items[0].AuditStatus);
    }

    [TestMethod]
    public async Task GetAuditHistory_ByNonOwner_ShouldReturnEmpty()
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

        var history = await service.GetAuditHistoryAsync(
            otherUserId,
            freightId);

        Assert.AreEqual(0, history.Count);
    }

    [TestMethod]
    public async Task AuditRecord_ShouldContainFreightVersion()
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
            freightVersion: 3);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await service.SubmitAsync(
            publisherId,
            freightId,
            new SubmitFreightAuditRequest { RowVersion = rowVersion });

        dbContext.ChangeTracker.Clear();

        var record = await dbContext.FreightAuditRecords
            .SingleAsync(x => x.FreightId == freightId);

        Assert.AreEqual(3, record.FreightVersion);
    }
}
