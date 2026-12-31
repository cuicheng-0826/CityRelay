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
/// 货源上架与审核历史服务集成测试（DB06）。
/// 取消管理员审核后，仅校验历史记录查询与自行上架留痕。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class FreightAuditServiceTests
{
    private static FreightAuditService CreateService(
        CityRelayDbContext dbContext)
    {
        return new FreightAuditService(dbContext);
    }

    private static FreightManagementService CreateManagementService(
        CityRelayDbContext dbContext)
    {
        return new FreightManagementService(
            dbContext,
            new SecurityCryptoService(
                Options.Create(new SecurityOptions())),
            new QuotationRecordWriter(dbContext));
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
    public async Task GetAuditHistory_AfterSelfPublish_ShouldReturnRecordWithVersion()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var managementService = CreateManagementService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightVersion: 3);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await managementService.ChangeStatusAsync(
            publisherId,
            freightId,
            new ChangeFreightStatusRequest
            {
                TargetStatus = FreightStatus.Recruiting,
                RowVersion = rowVersion
            });

        dbContext.ChangeTracker.Clear();

        var history = await service.GetAuditHistoryAsync(
            publisherId,
            freightId);

        Assert.AreEqual(1, history.Count);

        var record = history[0];
        Assert.AreEqual(AuditActionType.Approved, record.AuditAction);
        Assert.AreEqual(FreightAuditStatus.NotSubmitted, record.PreviousAuditStatus);
        Assert.AreEqual(FreightAuditStatus.Approved, record.CurrentAuditStatus);
        Assert.AreEqual(3, record.FreightVersion);
        Assert.AreEqual(publisherId, record.OperatorUserId);
        Assert.AreEqual(AuditOperatorType.NormalUser, record.OperatorType);
        StringAssert.Contains(record.AuditRemark, "发布人自行上架");
    }
}
