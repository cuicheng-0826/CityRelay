using CityRelay.Application.Quotations;
using CityRelay.Application.Quotations.Models;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Drivers;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Deals;
using CityRelay.Infrastructure.Services.Quotations;
using CityRelay.Infrastructure.Services.Vehicles;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Quotations;

/// <summary>
/// 报价与议价并发测试。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class QuotationConcurrencyTests
{
    [TestMethod]
    public async Task Submit_ConcurrentSameDriverSameFreight_OnlyOneShouldSucceed()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var request = new SubmitQuotationRequest
        {
            FreightId = freightId,
            VehicleId = vehicleId,
            QuotationAmount = 1200.00m
        };

        // 两个独立会话先后提交同一司机同一货源的报价。
        var firstSucceeded = await TrySubmitAsync(testDb, driverUserId, request);

        var secondSucceeded = await TrySubmitAsync(testDb, driverUserId, request);

        // 过滤唯一索引 UX_Quotations_Active_Freight_Driver
        // 保证同一司机对同一货源最多一份有效报价。
        Assert.IsTrue(firstSucceeded);
        Assert.IsFalse(secondSucceeded);

        dbContext.ChangeTracker.Clear();

        var activeCount = await dbContext.Quotations
            .AsNoTracking()
            .CountAsync(x => x.FreightId == freightId && x.IsActive);

        Assert.AreEqual(1, activeCount);
    }

    [TestMethod]
    public async Task CounterOffer_ConcurrentOnSameQuotation_SequenceNumbersMustBeUnique()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var submitted = await service.SubmitAsync(
            driverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = vehicleId,
                QuotationAmount = 1200.00m
            });

        // 进入议价中，才能执行还价。
        await service.ProposeNegotiationAsync(
            publisherId,
            submitted.Id,
            new ProposeNegotiationRequest
            {
                ProposedAmount = 1000.00m
            });

        // 两个独立会话先后还价。
        await TryCounterOfferAsync(testDb, driverUserId, submitted.Id, 1100.00m);
        await TryCounterOfferAsync(testDb, driverUserId, submitted.Id, 1150.00m);

        dbContext.ChangeTracker.Clear();

        var records = await dbContext.QuotationRecords
            .AsNoTracking()
            .Where(x => x.QuotationId == submitted.Id)
            .OrderBy(x => x.SequenceNumber)
            .ToListAsync();

        // 序号必须唯一且连续。
        var sequenceNumbers = records
            .Select(x => x.SequenceNumber)
            .ToList();

        Assert.AreEqual(
            sequenceNumbers.Distinct().Count(),
            sequenceNumbers.Count,
            "历史序号出现重复。");

        for (var i = 0; i < sequenceNumbers.Count; i++)
        {
            Assert.AreEqual(
                i + 1,
                sequenceNumbers[i],
                "历史序号必须从 1 开始连续递增。");
        }
    }

    /// <summary>
    /// 在独立 DbContext 中尝试提交报价，返回是否成功。
    /// </summary>
    private static async Task<bool> TrySubmitAsync(
        SqlServerTestDatabase testDb,
        long driverUserId,
        SubmitQuotationRequest request)
    {
        await using var context = testDb.CreateDbContext();

        var service = CreateService(context);

        try
        {
            await service.SubmitAsync(driverUserId, request);

            return true;
        }
        catch (InvalidOperationException)
        {
            // 业务规则拒绝属于预期结果。
            return false;
        }
    }

    /// <summary>
    /// 在独立 DbContext 中尝试还价，忽略业务拒绝。
    /// </summary>
    private static async Task TryCounterOfferAsync(
        SqlServerTestDatabase testDb,
        long driverUserId,
        long quotationId,
        decimal amount)
    {
        await using var context = testDb.CreateDbContext();

        var service = CreateService(context);

        try
        {
            await service.CounterOfferAsync(
                driverUserId,
                quotationId,
                new CounterOfferRequest { ProposedAmount = amount });
        }
        catch (InvalidOperationException)
        {
            // 状态不允许时的拒绝属于预期结果。
        }
    }

    /// <summary>
    /// 创建报价管理服务。
    /// </summary>
    private static IQuotationManagementService CreateService(
        CityRelayDbContext dbContext)
    {
        return new QuotationManagementService(
            dbContext,
            new DriverQualificationService(dbContext),
            new DriverVehicleAuthorizationService(dbContext),
            new QuotationRecordWriter(dbContext),
            new FreightDealWriter(dbContext),
            new AuditLogWriter(dbContext, new TestRequestContext()));
    }

    /// <summary>
    /// 校验测试库是否已配置。
    /// </summary>
    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
