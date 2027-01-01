using CityRelay.Application.Deals.Models;
using CityRelay.Application.Quotations.Models;
using CityRelay.Domain.Enums;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Quotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Deals;

/// <summary>
/// 成交并发测试。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class FreightDealConcurrencyTests
{
    [TestMethod]
    public async Task RequestClose_Concurrent_OnlyOneSucceedsAndSequenceUnique()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var setupContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(setupContext);
        await DealTestHelper.EnableDealCloseManualAuditAsync(setupContext);
        setupContext.ChangeTracker.Clear();

        var tasks = new[]
        {
            TryRequestCloseAsync(
                testDb,
                scenario.PublisherUserId,
                scenario.DealId,
                "货主申请解除"),
            TryRequestCloseAsync(
                testDb,
                scenario.DriverUserId,
                scenario.DealId,
                "司机申请解除")
        };

        var results = await Task.WhenAll(tasks);

        Assert.AreEqual(
            1,
            results.Count(x => x),
            "同一成交并发申请解除仅应有一次成功。");

        await using var verifyContext = testDb.CreateDbContext();

        var records = await verifyContext.FreightDealRecords
            .AsNoTracking()
            .Where(x => x.DealId == scenario.DealId)
            .OrderBy(x => x.SequenceNumber)
            .ToListAsync();

        Assert.AreEqual(2, records.Count);
        Assert.AreEqual(1, records[0].SequenceNumber);
        Assert.AreEqual(
            FreightDealActionType.DealCreated,
            records[0].ActionType);
        Assert.AreEqual(2, records[1].SequenceNumber);
        Assert.AreEqual(
            FreightDealActionType.CloseRequested,
            records[1].ActionType);

        var deal = await verifyContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.Id == scenario.DealId);

        Assert.AreEqual(
            FreightDealStatus.CancellationPending,
            deal.DealStatus);
    }

    [TestMethod]
    public async Task Accept_ConcurrentTwoQuotations_OnlyOneDealCreated()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var firstDriverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机甲");
        await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, firstDriverUserId);
        var firstVehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, firstDriverUserId);

        var second = await DealTestHelper.CreateAnotherQualifiedDriverAsync(
            dbContext);

        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var quotationService = DealTestHelper.CreateQuotationService(dbContext);

        var firstQuotation = await quotationService.SubmitAsync(
            firstDriverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = firstVehicleId,
                QuotationAmount = 1200.00m
            });

        var secondQuotation = await quotationService.SubmitAsync(
            second.DriverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = second.VehicleId,
                QuotationAmount = 1300.00m
            });

        dbContext.ChangeTracker.Clear();

        var results = await Task.WhenAll(
            TryAcceptAsync(testDb, publisherId, firstQuotation.Id),
            TryAcceptAsync(testDb, publisherId, secondQuotation.Id));

        Assert.AreEqual(
            1,
            results.Count(x => x),
            "同一货源并发接受仅应生成一条成交。");

        await using var verifyContext = testDb.CreateDbContext();

        var deals = await verifyContext.FreightDeals
            .AsNoTracking()
            .Where(x => x.FreightId == freightId)
            .ToListAsync();

        Assert.AreEqual(1, deals.Count);

        var others = await verifyContext.Quotations
            .AsNoTracking()
            .Where(x =>
                x.FreightId == freightId
                && x.Id != deals[0].QuotationId)
            .ToListAsync();

        foreach (var quotation in others)
        {
            Assert.AreEqual(
                QuotationStatus.Invalidated,
                quotation.QuotationStatus);
            Assert.IsFalse(quotation.IsActive);
        }

        var freight = await verifyContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(FreightStatus.Dealed, freight.FreightStatus);
    }

    [TestMethod]
    public async Task AcceptAndSubmit_Concurrent_NoActiveQuotationRemains()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var firstDriverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机甲");
        await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, firstDriverUserId);
        var firstVehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, firstDriverUserId);

        var second = await DealTestHelper.CreateAnotherQualifiedDriverAsync(
            dbContext);

        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var quotationService = DealTestHelper.CreateQuotationService(dbContext);

        var firstQuotation = await quotationService.SubmitAsync(
            firstDriverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = firstVehicleId,
                QuotationAmount = 1200.00m
            });

        dbContext.ChangeTracker.Clear();

        var acceptTask = TryAcceptAsync(
            testDb,
            publisherId,
            firstQuotation.Id);

        var submitTask = TrySubmitAsync(
            testDb,
            second.DriverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = second.VehicleId,
                QuotationAmount = 1400.00m
            });

        await Task.WhenAll(acceptTask, submitTask);

        Assert.IsTrue(acceptTask.Result, "接受报价应当成功。");

        await using var verifyContext = testDb.CreateDbContext();

        var deals = await verifyContext.FreightDeals
            .AsNoTracking()
            .Where(x => x.FreightId == freightId)
            .ToListAsync();

        Assert.AreEqual(1, deals.Count);

        // 无论并发提交是否成功，成交后货源下不应残留有效报价。
        var activeQuotations = await verifyContext.Quotations
            .AsNoTracking()
            .Where(x =>
                x.FreightId == freightId
                && x.Id != deals[0].QuotationId
                && x.IsActive)
            .CountAsync();

        Assert.AreEqual(0, activeQuotations);

        var freight = await verifyContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(FreightStatus.Dealed, freight.FreightStatus);
    }

    private static async Task<bool> TryRequestCloseAsync(
        SqlServerTestDatabase testDb,
        long requesterUserId,
        long dealId,
        string reason)
    {
        await using var context = testDb.CreateDbContext();

        var service = DealTestHelper.CreateDealService(context);

        try
        {
            await service.RequestCloseAsync(
                requesterUserId,
                dealId,
                new RequestDealCloseRequest { Reason = reason });

            return true;
        }
        catch (InvalidOperationException)
        {
            // 状态不允许时的拒绝属于预期结果。
            return false;
        }
    }

    private static async Task<bool> TryAcceptAsync(
        SqlServerTestDatabase testDb,
        long publisherUserId,
        long quotationId)
    {
        await using var context = testDb.CreateDbContext();

        var service = DealTestHelper.CreateQuotationService(context);

        try
        {
            await service.AcceptAsync(publisherUserId, quotationId);

            return true;
        }
        catch (InvalidOperationException)
        {
            // 竞争失败时的业务拒绝属于预期结果。
            return false;
        }
    }

    private static async Task<bool> TrySubmitAsync(
        SqlServerTestDatabase testDb,
        long driverUserId,
        SubmitQuotationRequest request)
    {
        await using var context = testDb.CreateDbContext();

        var service = DealTestHelper.CreateQuotationService(context);

        try
        {
            await service.SubmitAsync(driverUserId, request);

            return true;
        }
        catch (InvalidOperationException)
        {
            // 货源已成交时的业务拒绝属于预期结果。
            return false;
        }
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
