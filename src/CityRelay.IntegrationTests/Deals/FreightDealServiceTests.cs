using CityRelay.Application.Deals.Models;
using CityRelay.Domain.Entities.Deals;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Deals;

/// <summary>
/// 成交解除、取消与查询集成测试。
/// </summary>
[TestClass]
public sealed class FreightDealServiceTests
{
    [TestMethod]
    public async Task RequestClose_ByPublisher_ShouldMoveToCancellationPending()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);

        var result = await service.RequestCloseAsync(
            scenario.PublisherUserId,
            scenario.DealId,
            new RequestDealCloseRequest
            {
                Reason = "货主行程变更",
                Remark = "改期后再发布"
            });

        Assert.AreEqual(FreightDealStatus.CancellationPending, result.DealStatus);
        Assert.AreEqual(
            scenario.PublisherUserId,
            result.CloseRequestedByUserId);
        Assert.IsNotNull(result.CloseRequestedAt);
        Assert.AreEqual("货主行程变更", result.CloseRequestReason);
        Assert.IsNull(result.ClosedAt);

        var deal = await DealTestHelper.GetDealAsync(dbContext, scenario.DealId);

        Assert.AreEqual(FreightDealStatus.CancellationPending, deal.DealStatus);

        var records = await service.GetRecordsAsync(
            scenario.PublisherUserId,
            scenario.DealId);

        Assert.AreEqual(2, records.Count);
        Assert.AreEqual(FreightDealActionType.CloseRequested, records[1].ActionType);
        Assert.AreEqual(FreightDealStatus.Active, records[1].PreviousDealStatus);
        Assert.AreEqual(
            FreightDealStatus.CancellationPending,
            records[1].CurrentDealStatus);
        Assert.AreEqual(OperatorType.Shipper, records[1].OperatorType);
        Assert.AreEqual(scenario.PublisherUserId, records[1].OperatorUserId);
        Assert.AreEqual("货主行程变更", records[1].Reason);
        Assert.AreEqual(2, records[1].SequenceNumber);
    }

    [TestMethod]
    public async Task RequestClose_ByDriver_ShouldRecordDriverOperatorType()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);

        var result = await service.RequestCloseAsync(
            scenario.DriverUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "车辆故障无法承运" });

        Assert.AreEqual(FreightDealStatus.CancellationPending, result.DealStatus);
        Assert.AreEqual(scenario.DriverUserId, result.CloseRequestedByUserId);

        var records = await service.GetRecordsAsync(
            scenario.DriverUserId,
            scenario.DealId);

        Assert.AreEqual(2, records.Count);
        Assert.AreEqual(FreightDealActionType.CloseRequested, records[1].ActionType);
        Assert.AreEqual(OperatorType.Driver, records[1].OperatorType);
        Assert.AreEqual(scenario.DriverUserId, records[1].OperatorUserId);
    }

    [TestMethod]
    public async Task RequestClose_ByThirdParty_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);
        var outsiderUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "无关用户");

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.RequestCloseAsync(
                outsiderUserId,
                scenario.DealId,
                new RequestDealCloseRequest { Reason = "越权申请" }));

        var deal = await DealTestHelper.GetDealAsync(dbContext, scenario.DealId);

        Assert.AreEqual(FreightDealStatus.Active, deal.DealStatus);
        Assert.IsNull(deal.CloseRequestedByUserId);
    }

    [TestMethod]
    public async Task RequestClose_WithBlankReason_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            async () => await service.RequestCloseAsync(
                scenario.PublisherUserId,
                scenario.DealId,
                new RequestDealCloseRequest { Reason = "   " }));

        var deal = await DealTestHelper.GetDealAsync(dbContext, scenario.DealId);

        Assert.AreEqual(FreightDealStatus.Active, deal.DealStatus);
    }

    [TestMethod]
    public async Task RequestClose_WhenAlreadyPending_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);

        await service.RequestCloseAsync(
            scenario.PublisherUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "首次申请" });

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.RequestCloseAsync(
                scenario.DriverUserId,
                scenario.DealId,
                new RequestDealCloseRequest { Reason = "重复申请" }));

        var records = await service.GetRecordsAsync(
            scenario.PublisherUserId,
            scenario.DealId);

        Assert.AreEqual(2, records.Count);
    }

    [TestMethod]
    public async Task ConfirmClose_ByAdministrator_ShouldMoveToCancelled()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);
        var adminUserId = await DealTestHelper.CreateAdministratorAsync(dbContext);

        await service.RequestCloseAsync(
            scenario.PublisherUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "双方协商解除" });

        var result = await service.ConfirmCloseAsync(
            adminUserId,
            scenario.DealId,
            new ConfirmDealCloseRequest
            {
                Reason = "核对无误，确认解除",
                Remark = "已电话回访"
            });

        Assert.AreEqual(FreightDealStatus.Cancelled, result.DealStatus);
        Assert.AreEqual(adminUserId, result.ClosedByUserId);
        Assert.IsNotNull(result.ClosedAt);
        Assert.AreEqual("核对无误，确认解除", result.CloseReason);
        Assert.IsNull(result.CloseRequestedByUserId);
        Assert.IsNull(result.CloseRequestedAt);
        Assert.IsNull(result.CloseRequestReason);

        var deal = await DealTestHelper.GetDealAsync(dbContext, scenario.DealId);

        Assert.AreEqual(FreightDealStatus.Cancelled, deal.DealStatus);
        Assert.IsNull(deal.CloseRequestedByUserId);

        var records = await service.GetRecordsAsync(
            scenario.PublisherUserId,
            scenario.DealId);

        Assert.AreEqual(3, records.Count);
        Assert.AreEqual(FreightDealActionType.CloseConfirmed, records[2].ActionType);
        Assert.AreEqual(
            FreightDealStatus.CancellationPending,
            records[2].PreviousDealStatus);
        Assert.AreEqual(FreightDealStatus.Cancelled, records[2].CurrentDealStatus);
        Assert.AreEqual(OperatorType.PlatformAdmin, records[2].OperatorType);
        Assert.AreEqual(adminUserId, records[2].OperatorUserId);
        Assert.AreEqual("核对无误，确认解除", records[2].Reason);

        // 解除后货源保持已成交，不自动重新开放。
        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == scenario.FreightId);

        Assert.AreEqual(FreightStatus.Dealed, freight.FreightStatus);
    }

    [TestMethod]
    public async Task ConfirmClose_WithDisabledAdministrator_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);
        var disabledAdminId = await DealTestHelper.CreateAdministratorAsync(
            dbContext, UserStatus.Disabled);

        await service.RequestCloseAsync(
            scenario.PublisherUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "申请解除" });

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.ConfirmCloseAsync(
                disabledAdminId,
                scenario.DealId,
                new ConfirmDealCloseRequest { Reason = "确认解除" }));

        var deal = await DealTestHelper.GetDealAsync(dbContext, scenario.DealId);

        Assert.AreEqual(
            FreightDealStatus.CancellationPending,
            deal.DealStatus);
    }

    [TestMethod]
    public async Task ConfirmClose_WhenNotPending_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);
        var adminUserId = await DealTestHelper.CreateAdministratorAsync(dbContext);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.ConfirmCloseAsync(
                adminUserId,
                scenario.DealId,
                new ConfirmDealCloseRequest { Reason = "直接确认" }));

        var deal = await DealTestHelper.GetDealAsync(dbContext, scenario.DealId);

        Assert.AreEqual(FreightDealStatus.Active, deal.DealStatus);
    }

    [TestMethod]
    public async Task RejectClose_ShouldRestoreActiveAndKeepHistory()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);
        var adminUserId = await DealTestHelper.CreateAdministratorAsync(dbContext);

        await service.RequestCloseAsync(
            scenario.DriverUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "司机临时有事" });

        var result = await service.RejectCloseAsync(
            adminUserId,
            scenario.DealId,
            new RejectDealCloseRequest
            {
                Reason = "解除理由不成立",
                Remark = "司机仍具备承运能力"
            });

        Assert.AreEqual(FreightDealStatus.Active, result.DealStatus);
        Assert.IsNull(result.CloseRequestedByUserId);
        Assert.IsNull(result.CloseRequestedAt);
        Assert.IsNull(result.CloseRequestReason);
        Assert.IsNull(result.ClosedAt);
        Assert.IsNull(result.ClosedByUserId);
        Assert.IsNull(result.CloseReason);

        var records = await service.GetRecordsAsync(
            scenario.DriverUserId,
            scenario.DealId);

        // 历史只增不减：创建 + 申请 + 拒绝。
        Assert.AreEqual(3, records.Count);
        Assert.AreEqual(FreightDealActionType.CloseRequested, records[1].ActionType);
        Assert.AreEqual(FreightDealActionType.CloseRejected, records[2].ActionType);
        Assert.AreEqual(
            FreightDealStatus.CancellationPending,
            records[2].PreviousDealStatus);
        Assert.AreEqual(FreightDealStatus.Active, records[2].CurrentDealStatus);
        Assert.AreEqual(OperatorType.PlatformAdmin, records[2].OperatorType);
        Assert.AreEqual("解除理由不成立", records[2].Reason);
    }

    [TestMethod]
    public async Task Cancel_WhenActive_ShouldMoveToClosed()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);
        var adminUserId = await DealTestHelper.CreateAdministratorAsync(dbContext);

        var result = await service.CancelAsync(
            adminUserId,
            scenario.DealId,
            new CancelDealRequest { Reason = "货源信息严重失实" });

        Assert.AreEqual(FreightDealStatus.Closed, result.DealStatus);
        Assert.AreEqual(adminUserId, result.ClosedByUserId);
        Assert.IsNotNull(result.ClosedAt);
        Assert.AreEqual("货源信息严重失实", result.CloseReason);

        var records = await service.GetRecordsAsync(
            scenario.PublisherUserId,
            scenario.DealId);

        Assert.AreEqual(2, records.Count);
        Assert.AreEqual(FreightDealActionType.AdminCancelled, records[1].ActionType);
        Assert.AreEqual(FreightDealStatus.Active, records[1].PreviousDealStatus);
        Assert.AreEqual(FreightDealStatus.Closed, records[1].CurrentDealStatus);
        Assert.AreEqual(OperatorType.PlatformAdmin, records[1].OperatorType);
        Assert.AreEqual(adminUserId, records[1].OperatorUserId);

        // 成交记录仍存在，未物理删除。
        var dealCount = await dbContext.FreightDeals
            .AsNoTracking()
            .CountAsync(x => x.Id == scenario.DealId);

        Assert.AreEqual(1, dealCount);

        // 取消后货源保持已成交。
        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == scenario.FreightId);

        Assert.AreEqual(FreightStatus.Dealed, freight.FreightStatus);
    }

    [TestMethod]
    public async Task Cancel_WhenCancellationPending_ShouldClearRequestFields()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);
        var adminUserId = await DealTestHelper.CreateAdministratorAsync(dbContext);

        await service.RequestCloseAsync(
            scenario.PublisherUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "协商解除" });

        var result = await service.CancelAsync(
            adminUserId,
            scenario.DealId,
            new CancelDealRequest { Reason = "平台直接取消" });

        Assert.AreEqual(FreightDealStatus.Closed, result.DealStatus);
        Assert.IsNull(result.CloseRequestedByUserId);
        Assert.IsNull(result.CloseRequestedAt);
        Assert.IsNull(result.CloseRequestReason);

        var records = await service.GetRecordsAsync(
            scenario.PublisherUserId,
            scenario.DealId);

        Assert.AreEqual(3, records.Count);
        Assert.AreEqual(FreightDealActionType.AdminCancelled, records[2].ActionType);
        Assert.AreEqual(
            FreightDealStatus.CancellationPending,
            records[2].PreviousDealStatus);
        Assert.AreEqual(FreightDealStatus.Closed, records[2].CurrentDealStatus);
    }

    [TestMethod]
    public async Task Cancel_WhenTerminal_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);
        var adminUserId = await DealTestHelper.CreateAdministratorAsync(dbContext);

        await service.CancelAsync(
            adminUserId,
            scenario.DealId,
            new CancelDealRequest { Reason = "首次取消" });

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.CancelAsync(
                adminUserId,
                scenario.DealId,
                new CancelDealRequest { Reason = "重复取消" }));
    }

    [TestMethod]
    public async Task Cancel_WithUnknownDeal_ShouldThrowKeyNotFound()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = DealTestHelper.CreateDealService(dbContext);
        var adminUserId = await DealTestHelper.CreateAdministratorAsync(dbContext);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            async () => await service.CancelAsync(
                adminUserId,
                99999999L,
                new CancelDealRequest { Reason = "不存在的成交" }));
    }

    [TestMethod]
    public async Task Get_ShouldEnforcePartyVisibility()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);

        var publisherView = await service.GetAsync(
            scenario.PublisherUserId,
            scenario.DealId);

        var driverView = await service.GetAsync(
            scenario.DriverUserId,
            scenario.DealId);

        Assert.AreEqual(scenario.DealId, publisherView.Id);
        Assert.AreEqual(publisherView.DealNo, driverView.DealNo);

        var outsiderUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "无关用户");

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.GetAsync(
                outsiderUserId,
                scenario.DealId));

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.GetRecordsAsync(
                outsiderUserId,
                scenario.DealId));
    }

    [TestMethod]
    public async Task GetRecords_ShouldReturnSequentialAscendingOrder()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);
        var adminUserId = await DealTestHelper.CreateAdministratorAsync(dbContext);

        await service.RequestCloseAsync(
            scenario.PublisherUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "申请解除" });

        await service.RejectCloseAsync(
            adminUserId,
            scenario.DealId,
            new RejectDealCloseRequest { Reason = "拒绝解除" });

        await service.CancelAsync(
            adminUserId,
            scenario.DealId,
            new CancelDealRequest { Reason = "平台取消" });

        var records = await service.GetRecordsAsync(
            scenario.DriverUserId,
            scenario.DealId);

        Assert.AreEqual(4, records.Count);

        for (var index = 0; index < records.Count; index++)
        {
            Assert.AreEqual(index + 1, records[index].SequenceNumber);
        }

        Assert.AreEqual(FreightDealActionType.DealCreated, records[0].ActionType);
        Assert.IsNull(records[0].PreviousDealStatus);
        Assert.AreEqual(FreightDealStatus.Active, records[0].CurrentDealStatus);
        Assert.AreEqual(OperatorType.Shipper, records[0].OperatorType);
        Assert.AreEqual(scenario.PublisherUserId, records[0].OperatorUserId);

        Assert.AreEqual(FreightDealActionType.CloseRequested, records[1].ActionType);
        Assert.AreEqual(FreightDealActionType.CloseRejected, records[2].ActionType);
        Assert.AreEqual(FreightDealActionType.AdminCancelled, records[3].ActionType);
        Assert.AreEqual(FreightDealStatus.Closed, records[3].CurrentDealStatus);

        // 历史编号唯一。
        Assert.AreEqual(
            records.Count,
            records.Select(x => x.RecordNo).Distinct().Count());
    }

    [TestMethod]
    public async Task GetByFreight_ShouldRespectVisibility()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);

        var publisherDeals = await service.GetByFreightAsync(
            scenario.PublisherUserId,
            scenario.FreightId);

        var driverDeals = await service.GetByFreightAsync(
            scenario.DriverUserId,
            scenario.FreightId);

        Assert.AreEqual(1, publisherDeals.Count);
        Assert.AreEqual(1, driverDeals.Count);
        Assert.AreEqual(scenario.DealId, publisherDeals[0].Id);
        Assert.AreEqual(scenario.DealId, driverDeals[0].Id);

        var outsiderUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "无关用户");

        var outsiderDeals = await service.GetByFreightAsync(
            outsiderUserId,
            scenario.FreightId);

        Assert.AreEqual(0, outsiderDeals.Count);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            async () => await service.GetByFreightAsync(
                scenario.PublisherUserId,
                99999999L));
    }

    [TestMethod]
    public async Task GetByFreight_WhenDriverHasReregisteredProfile_ShouldReturnHistoricalDeal()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);

        await dbContext.Drivers
            .Where(x => x.Id == scenario.DriverId)
            .ExecuteUpdateAsync(x => x.SetProperty(
                d => d.DriverStatus,
                DriverStatus.Cancelled));

        await FreightTestHelper.CreateDriverAsync(
            dbContext,
            scenario.DriverUserId,
            DriverStatus.Normal,
            DriverAuditStatus.NotSubmitted);

        dbContext.ChangeTracker.Clear();

        var deals = await service.GetByFreightAsync(
            scenario.DriverUserId,
            scenario.FreightId);

        Assert.AreEqual(1, deals.Count);
        Assert.AreEqual(scenario.DealId, deals[0].Id);
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
