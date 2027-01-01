using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CityRelay.Application.Quotations.Models;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Quotations;
using CityRelay.IntegrationTests.WebApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Deals;

/// <summary>
/// 用户级「我的成交」状态筛选与只读查询端点集成测试。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class MyDealsStatusFilterTests
{
    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }

    [TestMethod]
    public async Task GetMyDealsAsync_WithDealStatus_ShouldFilterByStatus()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = DealTestHelper.CreateDealService(dbContext);

        var scenario1 = await DealTestHelper.CreateActiveDealAsync(dbContext);

        // 为同一货主与司机创建第二条成交，并置为解除处理中。
        var quotationService = DealTestHelper.CreateQuotationService(dbContext);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, scenario1.DriverUserId, plateNumber: "沪B88888");
        var freightId = await QuotationTestHelper
            .CreateRecruitingFreightAsync(dbContext, scenario1.PublisherUserId);
        var quotation = await quotationService.SubmitAsync(
            scenario1.DriverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = vehicleId,
                QuotationAmount = 1200.00m
            });
        await quotationService.AcceptAsync(
            scenario1.PublisherUserId, quotation.Id);
        dbContext.ChangeTracker.Clear();

        var deal2 = await dbContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.QuotationId == quotation.Id);
        var deal2Entity = await DealTestHelper.LoadDealAsync(
            dbContext, deal2.Id);
        deal2Entity.DealStatus = FreightDealStatus.CancellationPending;
        deal2Entity.CloseRequestedByUserId = scenario1.DriverUserId;
        deal2Entity.CloseRequestedAt = DateTime.UtcNow;
        deal2Entity.CloseRequestReason = "测试解除原因";
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var all = await service.GetMyDealsAsync(
            scenario1.PublisherUserId, 1, 10);
        Assert.AreEqual(2, all.TotalCount);

        var active = await service.GetMyDealsAsync(
            scenario1.PublisherUserId, 1, 10, FreightDealStatus.Active);
        Assert.AreEqual(1, active.TotalCount);
        Assert.AreEqual(scenario1.DealId, active.Items[0].Id);
        Assert.IsTrue(active.Items[0].AsShipper);

        var pending = await service.GetMyDealsAsync(
            scenario1.PublisherUserId, 1, 10,
            FreightDealStatus.CancellationPending);
        Assert.AreEqual(1, pending.TotalCount);
        Assert.AreEqual(deal2.Id, pending.Items[0].Id);
        Assert.IsTrue(pending.Items[0].AsShipper);

        var driverActive = await service.GetMyDealsAsync(
            scenario1.DriverUserId, 1, 10, FreightDealStatus.Active);
        Assert.AreEqual(1, driverActive.TotalCount);
        Assert.IsFalse(driverActive.Items[0].AsShipper);

        var closed = await service.GetMyDealsAsync(
            scenario1.PublisherUserId, 1, 10, FreightDealStatus.Closed);
        Assert.AreEqual(0, closed.TotalCount);

        var invalidStatus = await Assert.ThrowsExceptionAsync<
            InvalidOperationException>(
            async () => await service.GetMyDealsAsync(
                scenario1.PublisherUserId, 1, 10, (FreightDealStatus)99));
        Assert.AreEqual("成交状态无效。", invalidStatus.Message);
    }

    [TestMethod]
    public async Task MineEndpoints_ShouldEnforceAuthAndValidateStatus()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        using var factory = new CityRelayWebApplicationFactory(testDb);
        using var client = factory.CreateClient();

        var registerResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                providerCode = "PHONE",
                providerAppScope = "CITYRELAY_MINI",
                identityValue = "13900139000",
                nickname = "只读查询测试用户",
                password = "Secret123"
            });
        Assert.AreEqual(HttpStatusCode.OK, registerResponse.StatusCode);

        using var document = JsonDocument.Parse(
            await registerResponse.Content.ReadAsStringAsync());
        var accessToken =
            document.RootElement.GetProperty("accessToken").GetString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(accessToken));

        var unauthorizedQuotations = await client.GetAsync(
            "/api/quotations/mine");
        Assert.AreEqual(HttpStatusCode.Unauthorized, unauthorizedQuotations.StatusCode);

        var unauthorizedDeals = await client.GetAsync(
            "/api/deals/mine?dealStatus=1");
        Assert.AreEqual(HttpStatusCode.Unauthorized, unauthorizedDeals.StatusCode);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        var quotations = await client.GetAsync("/api/quotations/mine");
        Assert.AreEqual(HttpStatusCode.OK, quotations.StatusCode);

        var deals = await client.GetAsync("/api/deals/mine?dealStatus=1");
        Assert.AreEqual(HttpStatusCode.OK, deals.StatusCode);

        var invalidDeals = await client.GetAsync(
            "/api/deals/mine?dealStatus=99");
        Assert.AreEqual(HttpStatusCode.BadRequest, invalidDeals.StatusCode);

        var invalidQuotations = await client.GetAsync(
            "/api/quotations/mine?pageIndex=0");
        Assert.AreEqual(HttpStatusCode.BadRequest, invalidQuotations.StatusCode);
    }
}
