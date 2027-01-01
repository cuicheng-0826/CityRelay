using CityRelay.Application.Deals.Models;
using CityRelay.Application.Quotations.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Quotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Deals;

/// <summary>
/// 成交操作写入审计日志集成测试（DB13 统一接入）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class DealAuditTests
{
    [TestMethod]
    public async Task Accept_ShouldWriteDealCreateAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;

        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(dbContext, "司机");
        await QuotationTestHelper.CreateQualifiedDriverAsync(dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(dbContext, driverUserId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext,
            publisherId);

        var requestContext = new TestRequestContext(
            "trace-deal-accept",
            "10.2.3.4",
            "Deal-Client");

        var quotationService = DealTestHelper.CreateQuotationService(
            dbContext,
            requestContext);

        var quotation = await quotationService.SubmitAsync(
            driverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = vehicleId,
                QuotationAmount = 1200.00m
            });

        await quotationService.AcceptAsync(publisherId, quotation.Id);

        var deal = await dbContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.QuotationId == quotation.Id);

        var audit = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x => x.ModuleCode == AuditLogCodes.Modules.Deal &&
                              x.ActionCode == AuditLogCodes.Actions.DealCreate);

        Assert.AreEqual("trace-deal-accept", audit.TraceId);
        Assert.AreEqual("10.2.3.4", audit.ClientIp);
        Assert.AreEqual("Deal-Client", audit.UserAgent);
        Assert.AreEqual(AuditOperatorType.NormalUser, audit.ActorType);
        Assert.AreEqual(publisherId, audit.ActorUserId);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.Deal, audit.ResourceType);
        Assert.AreEqual(deal.DealNo, audit.ResourceId);
        Assert.AreEqual(AuditActionResult.Success, audit.ActionResult);
    }

    [TestMethod]
    public async Task CloseRequestAndConfirm_ShouldWriteAuditRows()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var adminId = await DealTestHelper.CreateAdministratorAsync(dbContext);

        var requestContext = new TestRequestContext("trace-deal-close");
        var dealService = DealTestHelper.CreateDealService(dbContext, requestContext);

        await dealService.RequestCloseAsync(
            scenario.PublisherUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "货主行程变更" });

        await dealService.ConfirmCloseAsync(
            adminId,
            scenario.DealId,
            new ConfirmDealCloseRequest { Reason = "双方确认解除" });

        var deal = await dbContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.Id == scenario.DealId);

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ModuleCode == AuditLogCodes.Modules.Deal &&
                        x.ActionCode != AuditLogCodes.Actions.DealCreate)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, audits.Count);

        Assert.AreEqual(AuditLogCodes.Actions.DealCloseRequest, audits[0].ActionCode);
        Assert.AreEqual(AuditOperatorType.NormalUser, audits[0].ActorType);
        Assert.AreEqual(scenario.PublisherUserId, audits[0].ActorUserId);
        Assert.AreEqual(deal.DealNo, audits[0].ResourceId);
        Assert.AreEqual("trace-deal-close", audits[0].TraceId);

        Assert.AreEqual(AuditLogCodes.Actions.DealCloseConfirm, audits[1].ActionCode);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, audits[1].ActorType);
        Assert.AreEqual(adminId, audits[1].ActorUserId);
        Assert.AreEqual(deal.DealNo, audits[1].ResourceId);
        Assert.AreEqual(AuditActionResult.Success, audits[1].ActionResult);
    }

    [TestMethod]
    public async Task RejectClose_ShouldWriteAuditRows()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;

        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);
        var adminId = await DealTestHelper.CreateAdministratorAsync(dbContext);
        var dealService = DealTestHelper.CreateDealService(dbContext);

        await dealService.RequestCloseAsync(
            scenario.DriverUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "司机车辆故障" });

        await dealService.RejectCloseAsync(
            adminId,
            scenario.DealId,
            new RejectDealCloseRequest { Reason = "证据不足，继续履约" });

        var deal = await dbContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.Id == scenario.DealId);

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ModuleCode == AuditLogCodes.Modules.Deal &&
                        x.ActionCode != AuditLogCodes.Actions.DealCreate)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, audits.Count);

        Assert.AreEqual(AuditLogCodes.Actions.DealCloseRequest, audits[0].ActionCode);
        Assert.AreEqual(AuditOperatorType.NormalUser, audits[0].ActorType);
        Assert.AreEqual(scenario.DriverUserId, audits[0].ActorUserId);
        Assert.AreEqual(deal.DealNo, audits[0].ResourceId);

        Assert.AreEqual(AuditLogCodes.Actions.DealCloseReject, audits[1].ActionCode);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, audits[1].ActorType);
        Assert.AreEqual(adminId, audits[1].ActorUserId);
        Assert.AreEqual(deal.DealNo, audits[1].ResourceId);
        Assert.AreEqual(AuditActionResult.Success, audits[1].ActionResult);
    }

    [TestMethod]
    public async Task AdminCancel_ShouldWriteAuditRow()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;

        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var adminId = await DealTestHelper.CreateAdministratorAsync(dbContext);
        var dealService = DealTestHelper.CreateDealService(dbContext);

        await dealService.CancelAsync(
            adminId,
            scenario.DealId,
            new CancelDealRequest { Reason = "平台合规取消" });

        var deal = await dbContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.Id == scenario.DealId);

        var audit = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x => x.ModuleCode == AuditLogCodes.Modules.Deal &&
                              x.ActionCode == AuditLogCodes.Actions.DealAdminCancel);

        Assert.AreEqual(AuditOperatorType.PlatformAdmin, audit.ActorType);
        Assert.AreEqual(adminId, audit.ActorUserId);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.Deal, audit.ResourceType);
        Assert.AreEqual(deal.DealNo, audit.ResourceId);
        Assert.AreEqual(AuditActionResult.Success, audit.ActionResult);
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
