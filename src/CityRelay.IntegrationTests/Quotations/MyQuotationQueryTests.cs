using CityRelay.Application.Quotations;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Deals;
using CityRelay.Infrastructure.Services.Drivers;
using CityRelay.Infrastructure.Services.Quotations;
using CityRelay.Infrastructure.Services.Vehicles;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Quotations;

/// <summary>
/// 用户级「我的报价」只读查询集成测试。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class MyQuotationQueryTests
{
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

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }

    [TestMethod]
    public async Task GetMyQuotationsAsync_ShouldReturnOnlyOwnDriverProfilesWithSummary()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "本人司机");
        var otherUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "他人司机");

        // 同一用户存在一份活跃档案与一份历史注销档案，均应纳入本人报价列表。
        var driverId1 = await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var now = DateTime.UtcNow;
        var cancelledDriver = new Domain.Entities.Drivers.Driver
        {
            DriverNo = Guid.NewGuid().ToString("N"),
            UserId = driverUserId,
            DriverName = "历史注销司机",
            DriverStatus = DriverStatus.Cancelled,
            AuditStatus = DriverAuditStatus.Approved,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.Drivers.Add(cancelledDriver);
        await dbContext.SaveChangesAsync();
        var driverId2 = cancelledDriver.Id;

        var otherDriverId = await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, otherUserId);

        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var otherVehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, otherUserId, plateNumber: "沪B99999");
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId,
            pricingType: FreightPricingType.FixedNegotiable,
            expectedPrice: 1500.00m);

        await QuotationTestHelper.CreateQuotationAsync(
            dbContext, freightId, driverId1, vehicleId,
            quotationAmount: 1200.00m,
            status: QuotationStatus.PendingShipperConfirmation);
        await QuotationTestHelper.CreateQuotationAsync(
            dbContext, freightId, driverId2, vehicleId,
            quotationAmount: 1300.00m,
            status: QuotationStatus.Negotiating);
        await QuotationTestHelper.CreateQuotationAsync(
            dbContext, freightId, otherDriverId, otherVehicleId,
            quotationAmount: 1400.00m);

        var result = await service.GetMyQuotationsAsync(driverUserId, 1, 10);

        Assert.AreEqual(2, result.TotalCount);
        Assert.AreEqual(2, result.Items.Count);
        Assert.IsTrue(result.Items.All(x =>
            x.QuotationAmount == 1200.00m || x.QuotationAmount == 1300.00m));
        Assert.IsTrue(result.Items.All(x => x.FreightId == freightId));
        Assert.IsTrue(result.Items.All(x =>
            x.FreightTitle == "上海到北京钢材运输"));
        Assert.IsTrue(result.Items.All(x => x.ExpectedPrice == 1500.00m));
        Assert.IsTrue(result.Items.All(x =>
            x.FreightStatus == FreightStatus.Recruiting));
        Assert.IsTrue(result.Items.All(x =>
            x.OriginCityCode == "1101" && x.DestinationCityCode == "3101"));

        var emptyResult = await service.GetMyQuotationsAsync(publisherId, 1, 10);
        Assert.AreEqual(0, emptyResult.TotalCount);
        Assert.AreEqual(0, emptyResult.Items.Count);
    }

    [TestMethod]
    public async Task GetMyQuotationsAsync_ShouldPaginateAndExposeLatestRecord()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        var driverId = await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var freightId1 = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);
        var freightId2 = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);
        var freightId3 = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var quotationId = await QuotationTestHelper.CreateQuotationAsync(
            dbContext, freightId1, driverId, vehicleId,
            quotationAmount: 1200.00m,
            status: QuotationStatus.Negotiating);
        await QuotationTestHelper.CreateQuotationAsync(
            dbContext, freightId2, driverId, vehicleId,
            quotationAmount: 1250.00m);
        await QuotationTestHelper.CreateQuotationAsync(
            dbContext, freightId3, driverId, vehicleId,
            quotationAmount: 1300.00m);

        dbContext.QuotationRecords.Add(
            new Domain.Entities.Quotations.QuotationRecord
            {
                RecordNo = "QR" + Guid.NewGuid().ToString("N")[..12],
                QuotationId = quotationId,
                SequenceNumber = 2,
                FreightVersion = 1,
                ActionType = QuotationActionType.ShipperNegotiationProposed,
                PreviousAmount = 1200.00m,
                CurrentAmount = 1150.00m,
                OperatorType = OperatorType.Shipper,
                CreatedAt = DateTime.UtcNow
            });
        await dbContext.SaveChangesAsync();

        var firstPage = await service.GetMyQuotationsAsync(driverUserId, 1, 2);
        Assert.AreEqual(3, firstPage.TotalCount);
        Assert.AreEqual(2, firstPage.Items.Count);
        Assert.AreEqual(1, firstPage.PageIndex);
        Assert.AreEqual(2, firstPage.PageSize);

        var secondPage = await service.GetMyQuotationsAsync(driverUserId, 2, 2);
        Assert.AreEqual(1, secondPage.Items.Count);

        var negotiated = firstPage.Items
            .Concat(secondPage.Items)
            .Single(x => x.Id == quotationId);
        Assert.AreEqual(
            QuotationActionType.ShipperNegotiationProposed,
            negotiated.LatestRecordActionType);
        Assert.AreEqual(1150.00m, negotiated.LatestRecordAmount);
    }

    [TestMethod]
    public async Task GetMyQuotationsAsync_ShouldValidatePaging()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var service = CreateService(testDb.DbContext);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.GetMyQuotationsAsync(1, 0, 10));
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.GetMyQuotationsAsync(1, 1, 0));
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.GetMyQuotationsAsync(1, 1, 51));
    }
}
