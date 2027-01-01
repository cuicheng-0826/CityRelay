using CityRelay.Application.Deals.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Configs;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Deals;

/// <summary>
/// 成交解除人工审核开关与自动确认集成测试。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class DealCloseReviewToggleTests
{
    private const string AutoApproveRemark = "无需人工审核，系统自动通过";

    [TestMethod]
    public async Task RequestClose_DefaultAutoConfirm_ShouldCancelWithSystemHistoryAndAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);

        var result = await service.RequestCloseAsync(
            scenario.PublisherUserId,
            scenario.DealId,
            new RequestDealCloseRequest
            {
                Reason = "货主行程变更",
                Remark = "改期后再发布"
            });

        Assert.AreEqual(FreightDealStatus.Cancelled, result.DealStatus);
        Assert.AreEqual(scenario.PublisherUserId, result.ClosedByUserId);
        Assert.IsNotNull(result.ClosedAt);
        Assert.AreEqual("货主行程变更", result.CloseReason);
        Assert.IsNull(result.CloseRequestedByUserId);
        Assert.IsNull(result.CloseRequestedAt);
        Assert.IsNull(result.CloseRequestReason);

        var deal = await DealTestHelper.GetDealAsync(dbContext, scenario.DealId);
        Assert.AreEqual(FreightDealStatus.Cancelled, deal.DealStatus);
        Assert.IsNull(deal.CloseRequestedByUserId);
        Assert.AreEqual(scenario.PublisherUserId, deal.ClosedByUserId);

        var records = await service.GetRecordsAsync(
            scenario.PublisherUserId,
            scenario.DealId);

        Assert.AreEqual(3, records.Count);

        Assert.AreEqual(FreightDealActionType.CloseRequested, records[1].ActionType);
        Assert.AreEqual(FreightDealStatus.Active, records[1].PreviousDealStatus);
        Assert.AreEqual(
            FreightDealStatus.CancellationPending,
            records[1].CurrentDealStatus);
        Assert.AreEqual(OperatorType.Shipper, records[1].OperatorType);
        Assert.AreEqual(scenario.PublisherUserId, records[1].OperatorUserId);
        Assert.AreEqual("货主行程变更", records[1].Reason);
        Assert.AreEqual("改期后再发布", records[1].Remark);
        Assert.AreEqual(2, records[1].SequenceNumber);

        Assert.AreEqual(FreightDealActionType.CloseConfirmed, records[2].ActionType);
        Assert.AreEqual(
            FreightDealStatus.CancellationPending,
            records[2].PreviousDealStatus);
        Assert.AreEqual(FreightDealStatus.Cancelled, records[2].CurrentDealStatus);
        Assert.AreEqual(OperatorType.System, records[2].OperatorType);
        Assert.IsNull(records[2].OperatorUserId);
        Assert.AreEqual("货主行程变更", records[2].Reason);
        Assert.AreEqual(AutoApproveRemark, records[2].Remark);
        Assert.AreEqual(3, records[2].SequenceNumber);

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ModuleCode == AuditLogCodes.Modules.Deal
                        && x.ActionCode != AuditLogCodes.Actions.DealCreate)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, audits.Count);

        Assert.AreEqual(AuditLogCodes.Actions.DealCloseRequest, audits[0].ActionCode);
        Assert.AreEqual(AuditOperatorType.NormalUser, audits[0].ActorType);
        Assert.AreEqual(scenario.PublisherUserId, audits[0].ActorUserId);

        Assert.AreEqual(AuditLogCodes.Actions.DealCloseConfirm, audits[1].ActionCode);
        Assert.AreEqual(AuditOperatorType.System, audits[1].ActorType);
        Assert.IsNull(audits[1].ActorUserId);
        Assert.AreEqual(AuditActionResult.Success, audits[1].ActionResult);
        StringAssert.Contains(audits[1].ActionSummary, "系统自动确认解除");

        // 解除后货源保持已成交，不自动重新开放。
        dbContext.ChangeTracker.Clear();
        var freight = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == scenario.FreightId);
        Assert.AreEqual(FreightStatus.Dealed, freight.FreightStatus);
    }

    [TestMethod]
    public async Task RequestClose_ByDriver_DefaultAutoConfirm_ShouldRecordDriverRequestAndSystemConfirm()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);

        var result = await service.RequestCloseAsync(
            scenario.DriverUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "车辆故障无法承运" });

        Assert.AreEqual(FreightDealStatus.Cancelled, result.DealStatus);
        Assert.AreEqual(scenario.DriverUserId, result.ClosedByUserId);

        var records = await service.GetRecordsAsync(
            scenario.DriverUserId,
            scenario.DealId);

        Assert.AreEqual(3, records.Count);
        Assert.AreEqual(OperatorType.Driver, records[1].OperatorType);
        Assert.AreEqual(scenario.DriverUserId, records[1].OperatorUserId);
        Assert.AreEqual(OperatorType.System, records[2].OperatorType);
        Assert.IsNull(records[2].OperatorUserId);
    }

    [TestMethod]
    public async Task RequestClose_WhenManualAuditEnabled_ShouldStayPending()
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
            new RequestDealCloseRequest { Reason = "货主行程变更" });

        Assert.AreEqual(FreightDealStatus.CancellationPending, result.DealStatus);
        Assert.AreEqual(scenario.PublisherUserId, result.CloseRequestedByUserId);
        Assert.IsNotNull(result.CloseRequestedAt);
        Assert.AreEqual("货主行程变更", result.CloseRequestReason);
        Assert.IsNull(result.ClosedAt);
        Assert.IsNull(result.ClosedByUserId);

        var records = await service.GetRecordsAsync(
            scenario.PublisherUserId,
            scenario.DealId);

        Assert.AreEqual(2, records.Count);
        Assert.AreEqual(FreightDealActionType.CloseRequested, records[1].ActionType);
        Assert.AreEqual(
            FreightDealStatus.CancellationPending,
            records[1].CurrentDealStatus);

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ModuleCode == AuditLogCodes.Modules.Deal
                        && x.ActionCode != AuditLogCodes.Actions.DealCreate)
            .ToListAsync();

        Assert.AreEqual(1, audits.Count);
        Assert.AreEqual(AuditLogCodes.Actions.DealCloseRequest, audits[0].ActionCode);
    }

    [TestMethod]
    public async Task ToggleState_ShouldReflectSwitchAndPendingCount_AndDenyNormalUser()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var normalUserId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");
        var service = DealTestHelper.CreateDealService(dbContext);

        var initial = await service.GetCloseReviewToggleStateAsync(adminId);
        Assert.IsFalse(initial.ManualAuditEnabled);
        Assert.AreEqual(0, initial.PendingCount);

        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);

        await service.RequestCloseAsync(
            scenario.PublisherUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "申请解除" });

        var enabled = await service.GetCloseReviewToggleStateAsync(adminId);
        Assert.IsTrue(enabled.ManualAuditEnabled);
        Assert.AreEqual(1, enabled.PendingCount);

        // 禁用配置后按关闭处理，已有待审核数量保持。
        await dbContext.SystemConfigurations
            .Where(x => x.ConfigKey == SystemConfigurationReader.DealCloseManualAuditKey)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsEnabled, false)
                .SetProperty(x => x.ConfigValue, "false"));
        dbContext.ChangeTracker.Clear();

        var disabled = await service.GetCloseReviewToggleStateAsync(adminId);
        Assert.IsFalse(disabled.ManualAuditEnabled);
        Assert.AreEqual(1, disabled.PendingCount);

        var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetCloseReviewToggleStateAsync(normalUserId));
        Assert.AreEqual("无权执行成交管理操作。", exception.Message);

        var failure = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x => x.ActionCode == AuditLogCodes.Actions.AccessDenied);
        Assert.AreEqual(AuditLogCodes.Modules.Deal, failure.ModuleCode);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.Deal, failure.ResourceType);
        Assert.AreEqual(normalUserId, failure.ActorUserId);
        Assert.AreEqual(AuditActionResult.Failure, failure.ActionResult);
        StringAssert.Contains(failure.ActionSummary, "DEAL_MANAGE");
    }

    [TestMethod]
    public async Task AutoConfirmPending_ShouldConfirmOnlyPendingAndWriteAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var pending = await DealTestHelper.CreateActiveDealAsync(
            dbContext, plateNumber: "沪A20001");
        var active = await DealTestHelper.CreateActiveDealAsync(
            dbContext, plateNumber: "沪A20002");
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);

        await service.RequestCloseAsync(
            pending.PublisherUserId,
            pending.DealId,
            new RequestDealCloseRequest { Reason = "协商解除" });

        // 关闭开关后执行一键自动确认。
        await dbContext.SystemConfigurations
            .Where(x => x.ConfigKey == SystemConfigurationReader.DealCloseManualAuditKey)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsEnabled, false)
                .SetProperty(x => x.ConfigValue, "false"));
        dbContext.ChangeTracker.Clear();

        var result = await service.AutoConfirmPendingCloseAsync(adminId);
        Assert.AreEqual(1, result.ConfirmedCount);

        var confirmed = await DealTestHelper.GetDealAsync(dbContext, pending.DealId);
        Assert.AreEqual(FreightDealStatus.Cancelled, confirmed.DealStatus);
        Assert.AreEqual(adminId, confirmed.ClosedByUserId);
        Assert.IsNotNull(confirmed.ClosedAt);
        Assert.AreEqual("协商解除", confirmed.CloseReason);
        Assert.IsNull(confirmed.CloseRequestedByUserId);
        Assert.IsNull(confirmed.CloseRequestedAt);
        Assert.IsNull(confirmed.CloseRequestReason);

        var records = await service.GetRecordsAsync(
            pending.PublisherUserId,
            pending.DealId);
        Assert.AreEqual(3, records.Count);
        Assert.AreEqual(FreightDealActionType.CloseConfirmed, records[2].ActionType);
        Assert.AreEqual(
            FreightDealStatus.CancellationPending,
            records[2].PreviousDealStatus);
        Assert.AreEqual(FreightDealStatus.Cancelled, records[2].CurrentDealStatus);
        Assert.AreEqual(OperatorType.PlatformAdmin, records[2].OperatorType);
        Assert.AreEqual(adminId, records[2].OperatorUserId);
        Assert.AreEqual("协商解除", records[2].Reason);
        Assert.AreEqual(AutoApproveRemark, records[2].Remark);

        // 非待审核成交保持不变。
        var untouched = await DealTestHelper.GetDealAsync(dbContext, active.DealId);
        Assert.AreEqual(FreightDealStatus.Active, untouched.DealStatus);

        var audit = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x => x.ActionCode == AuditLogCodes.Actions.DealCloseAutoConfirm);
        Assert.AreEqual(AuditLogCodes.Modules.Deal, audit.ModuleCode);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.Deal, audit.ResourceType);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, audit.ActorType);
        Assert.AreEqual(adminId, audit.ActorUserId);
        Assert.AreEqual(AuditActionResult.Success, audit.ActionResult);
        StringAssert.Contains(audit.ActionSummary, "1 条");

        var again = await service.AutoConfirmPendingCloseAsync(adminId);
        Assert.AreEqual(0, again.ConfirmedCount);
    }

    [TestMethod]
    public async Task AutoConfirmPending_WhenManualEnabledOrNoPermission_ShouldReject()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var normalUserId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var service = DealTestHelper.CreateDealService(dbContext);

        await service.RequestCloseAsync(
            scenario.PublisherUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "申请解除" });

        var enabledException = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.AutoConfirmPendingCloseAsync(adminId));
        Assert.AreEqual("人工审核开关开启时不能批量自动通过。", enabledException.Message);

        var deal = await DealTestHelper.GetDealAsync(dbContext, scenario.DealId);
        Assert.AreEqual(FreightDealStatus.CancellationPending, deal.DealStatus);

        var denied = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.AutoConfirmPendingCloseAsync(normalUserId));
        Assert.AreEqual("无权执行成交管理操作。", denied.Message);

        var failure = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x => x.ActionCode == AuditLogCodes.Actions.AccessDenied);
        Assert.AreEqual(normalUserId, failure.ActorUserId);
        Assert.AreEqual(AuditActionResult.Failure, failure.ActionResult);
        StringAssert.Contains(failure.ActionSummary, "一键自动确认待审核解除申请");

        deal = await DealTestHelper.GetDealAsync(dbContext, scenario.DealId);
        Assert.AreEqual(FreightDealStatus.CancellationPending, deal.DealStatus);
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
