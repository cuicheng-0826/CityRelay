using CityRelay.Application.Quotations.Models;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Quotations;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Quotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Deals;

/// <summary>
/// 接受报价生成成交的集成测试（事务闭环与快照）。
/// </summary>
[TestClass]
public sealed class FreightDealAcceptTests
{
    [TestMethod]
    public async Task Accept_ShouldSolidifyFullSnapshot()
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
            dbContext, driverUserId, plateNumber: "沪A88888");
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var loadingStart = DateTime.UtcNow.AddDays(2);
        var loadingEnd = loadingStart.AddHours(4);

        var freight = await dbContext.Freights
            .SingleAsync(x => x.Id == freightId);

        freight.CargoDescription = "热轧卷板";
        freight.Weight = 25.5m;
        freight.WeightUnit = 1;
        freight.Volume = 30m;
        freight.VolumeUnit = 1;
        freight.Quantity = 10m;
        freight.QuantityUnit = 1;
        freight.OriginDistrictCode = "310101";
        freight.OriginAddressCiphertext = [1, 2, 3, 4];
        freight.DestinationDistrictCode = "110101";
        freight.DestinationAddressCiphertext = [5, 6, 7];
        freight.LoadingTimeType = FreightLoadingTimeType.SpecifiedRange;
        freight.LoadingStartAt = loadingStart;
        freight.LoadingEndAt = loadingEnd;
        freight.RequiredVehicleType = VehicleType.Tractor;

        await dbContext.SaveChangesAsync();

        var quotationService = DealTestHelper.CreateQuotationService(dbContext);

        var submitted = await quotationService.SubmitAsync(
            driverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = vehicleId,
                QuotationAmount = 1500.00m
            });

        var accepted = await quotationService.AcceptAsync(
            publisherId,
            submitted.Id);

        Assert.AreEqual(QuotationStatus.Dealed, accepted.QuotationStatus);

        dbContext.ChangeTracker.Clear();

        var deal = await dbContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.QuotationId == submitted.Id);

        Assert.AreEqual(FreightDealStatus.Active, deal.DealStatus);
        Assert.AreEqual(publisherId, deal.PublisherUserId);
        Assert.AreEqual(vehicleId, deal.VehicleId);
        Assert.AreEqual(submitted.FreightVersion, deal.FreightVersion);
        Assert.AreEqual(1500.00m, deal.DealAmount);
        Assert.AreEqual("CNY", deal.CurrencyCode);
        Assert.IsTrue(deal.DealNo.Length <= 32);

        // 货源快照。
        Assert.AreEqual("上海到北京钢材运输", deal.FreightTitleSnapshot);
        Assert.AreEqual("钢材", deal.CargoNameSnapshot);
        Assert.AreEqual("热轧卷板", deal.CargoDescriptionSnapshot);
        Assert.AreEqual(25.5m, deal.WeightSnapshot);
        Assert.AreEqual((byte?)1, deal.WeightUnitSnapshot);
        Assert.AreEqual(30m, deal.VolumeSnapshot);
        Assert.AreEqual((byte?)1, deal.VolumeUnitSnapshot);
        Assert.AreEqual(10m, deal.QuantitySnapshot);
        Assert.AreEqual((byte?)1, deal.QuantityUnitSnapshot);
        Assert.AreEqual("310101", deal.OriginDistrictCodeSnapshot);
        Assert.AreEqual("110101", deal.DestinationDistrictCodeSnapshot);
        CollectionAssert.AreEqual(
            new byte[] { 1, 2, 3, 4 },
            deal.OriginAddressCiphertextSnapshot);
        CollectionAssert.AreEqual(
            new byte[] { 5, 6, 7 },
            deal.DestinationAddressCiphertextSnapshot);
        Assert.AreEqual(
            FreightLoadingTimeType.SpecifiedRange,
            deal.LoadingTimeTypeSnapshot);
        Assert.IsNotNull(deal.LoadingStartAtSnapshot);
        Assert.IsTrue(
            Math.Abs(
                (deal.LoadingStartAtSnapshot.Value - loadingStart)
                .TotalMilliseconds) < 5);
        Assert.IsTrue(
            Math.Abs(
                (deal.LoadingEndAtSnapshot!.Value - loadingEnd)
                .TotalMilliseconds) < 5);
        Assert.AreEqual(
            VehicleType.Tractor,
            deal.RequiredVehicleTypeSnapshot);

        // 车辆快照。
        Assert.AreEqual("沪A88888", deal.VehiclePlateNumberSnapshot);
        Assert.AreEqual(VehicleType.Tractor, deal.VehicleTypeSnapshot);
        Assert.AreEqual(13.5m, deal.VehicleLengthSnapshot);
        Assert.AreEqual(30m, deal.VehicleLoadWeightSnapshot);

        // 后续修改货源不覆盖已保存快照。
        dbContext.ChangeTracker.Clear();

        var modifiedFreight = await dbContext.Freights
            .SingleAsync(x => x.Id == freightId);

        modifiedFreight.CargoName = "铝材";
        modifiedFreight.CargoDescription = "已变更";
        modifiedFreight.OriginAddressCiphertext = [9, 9];

        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var reloaded = await dbContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.Id == deal.Id);

        Assert.AreEqual("钢材", reloaded.CargoNameSnapshot);
        Assert.AreEqual("热轧卷板", reloaded.CargoDescriptionSnapshot);
        CollectionAssert.AreEqual(
            new byte[] { 1, 2, 3, 4 },
            reloaded.OriginAddressCiphertextSnapshot);
    }

    [TestMethod]
    public async Task Accept_ShouldInvalidateOtherQuotationsAndWriteQuotationHistory()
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

        await quotationService.AcceptAsync(
            publisherId,
            firstQuotation.Id);

        dbContext.ChangeTracker.Clear();

        var acceptedRow = await dbContext.Quotations
            .AsNoTracking()
            .SingleAsync(x => x.Id == firstQuotation.Id);

        Assert.AreEqual(QuotationStatus.Dealed, acceptedRow.QuotationStatus);
        Assert.IsFalse(acceptedRow.IsActive);

        var invalidatedRow = await dbContext.Quotations
            .AsNoTracking()
            .SingleAsync(x => x.Id == secondQuotation.Id);

        Assert.AreEqual(
            QuotationStatus.Invalidated,
            invalidatedRow.QuotationStatus);
        Assert.IsFalse(invalidatedRow.IsActive);
        Assert.IsNotNull(invalidatedRow.InvalidatedAt);

        var recordService = new QuotationRecordService(dbContext);

        var acceptedHistory = await recordService.GetHistoryAsync(
            firstDriverUserId,
            firstQuotation.Id);

        Assert.AreEqual(3, acceptedHistory.Count);
        Assert.AreEqual(
            QuotationActionType.SystemDealCompleted,
            acceptedHistory[2].ActionType);
        Assert.AreEqual(OperatorType.System, acceptedHistory[2].OperatorType);
        Assert.IsNull(acceptedHistory[2].OperatorUserId);

        var invalidatedHistory = await recordService.GetHistoryAsync(
            second.DriverUserId,
            secondQuotation.Id);

        Assert.AreEqual(2, invalidatedHistory.Count);
        Assert.AreEqual(
            QuotationActionType.SystemInvalidated,
            invalidatedHistory[1].ActionType);
        Assert.AreEqual(
            OperatorType.System,
            invalidatedHistory[1].OperatorType);
        Assert.AreEqual(
            (byte)QuotationStatus.PendingShipperConfirmation,
            invalidatedHistory[1].PreviousStatus);
        Assert.AreEqual(
            (byte)QuotationStatus.Invalidated,
            invalidatedHistory[1].CurrentStatus);

        // 货源仅有一条成交记录。
        var dealCount = await dbContext.FreightDeals
            .AsNoTracking()
            .CountAsync(x => x.FreightId == freightId);

        Assert.AreEqual(1, dealCount);

        var freight = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(FreightStatus.Dealed, freight.FreightStatus);
    }

    [TestMethod]
    public async Task Accept_WhenFreightNotRecruiting_ShouldBeRejected()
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

        var quotationService = DealTestHelper.CreateQuotationService(dbContext);

        var quotation = await quotationService.SubmitAsync(
            driverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = vehicleId,
                QuotationAmount = 1200.00m
            });

        await dbContext.Freights
            .Where(x => x.Id == freightId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.FreightStatus,
                    FreightStatus.Paused));

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await quotationService.AcceptAsync(
                publisherId,
                quotation.Id));

        var dealCount = await dbContext.FreightDeals
            .AsNoTracking()
            .CountAsync(x => x.FreightId == freightId);

        Assert.AreEqual(0, dealCount);

        var quotationRow = await dbContext.Quotations
            .AsNoTracking()
            .SingleAsync(x => x.Id == quotation.Id);

        Assert.AreEqual(
            QuotationStatus.PendingShipperConfirmation,
            quotationRow.QuotationStatus);
    }

    [TestMethod]
    public async Task Accept_WhenDriverQualificationRevoked_ShouldRollback()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        var driverId = await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var quotationService = DealTestHelper.CreateQuotationService(dbContext);

        var quotation = await quotationService.SubmitAsync(
            driverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = vehicleId,
                QuotationAmount = 1200.00m
            });

        // 提交后司机被禁用，资格不再满足。
        await dbContext.Drivers
            .Where(x => x.Id == driverId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.DriverStatus,
                    DriverStatus.Disabled));

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await quotationService.AcceptAsync(
                publisherId,
                quotation.Id));

        var dealCount = await dbContext.FreightDeals
            .AsNoTracking()
            .CountAsync(x => x.FreightId == freightId);

        Assert.AreEqual(0, dealCount);

        var freight = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(FreightStatus.Recruiting, freight.FreightStatus);

        var quotationRow = await dbContext.Quotations
            .AsNoTracking()
            .SingleAsync(x => x.Id == quotation.Id);

        Assert.AreEqual(
            QuotationStatus.PendingShipperConfirmation,
            quotationRow.QuotationStatus);
    }

    [TestMethod]
    public async Task Accept_TwiceOnSameQuotation_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);

        dbContext.ChangeTracker.Clear();

        var quotationService = DealTestHelper.CreateQuotationService(dbContext);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await quotationService.AcceptAsync(
                scenario.PublisherUserId,
                scenario.QuotationId));

        var dealCount = await dbContext.FreightDeals
            .AsNoTracking()
            .CountAsync(x => x.QuotationId == scenario.QuotationId);

        Assert.AreEqual(1, dealCount);
    }

    [TestMethod]
    public async Task Accept_SecondQuotationAfterDeal_ShouldBeRejected()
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

        await quotationService.AcceptAsync(
            publisherId,
            firstQuotation.Id);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await quotationService.AcceptAsync(
                publisherId,
                secondQuotation.Id));

        var dealCount = await dbContext.FreightDeals
            .AsNoTracking()
            .CountAsync(x => x.FreightId == freightId);

        Assert.AreEqual(1, dealCount);
    }

    [TestMethod]
    public async Task Submit_AfterFreightDealed_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var third = await DealTestHelper.CreateAnotherQualifiedDriverAsync(
            dbContext);

        dbContext.ChangeTracker.Clear();

        var quotationService = DealTestHelper.CreateQuotationService(dbContext);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await quotationService.SubmitAsync(
                third.DriverUserId,
                new SubmitQuotationRequest
                {
                    FreightId = scenario.FreightId,
                    VehicleId = third.VehicleId,
                    QuotationAmount = 1400.00m
                }));

        var quotationCount = await dbContext.Quotations
            .AsNoTracking()
            .CountAsync(x => x.FreightId == scenario.FreightId);

        Assert.AreEqual(1, quotationCount);
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
