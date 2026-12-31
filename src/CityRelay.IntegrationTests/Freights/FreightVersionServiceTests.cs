using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Entities.Quotations;
using CityRelay.Domain.Entities.Vehicles;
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
/// 货源版本控制与旧报价失效集成测试（DB06）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class FreightVersionServiceTests
{
    private static FreightManagementService CreateService(
        CityRelayDbContext dbContext)
    {
        return new FreightManagementService(
            dbContext,
            new SecurityCryptoService(
                Options.Create(new SecurityOptions())),
            new QuotationRecordWriter(dbContext));
    }

    private static async Task<long> CreateVehicleAsync(
        CityRelayDbContext dbContext,
        long ownerUserId)
    {
        var now = DateTime.UtcNow;

        var vehicle = new Vehicle
        {
            VehicleNo = Guid.NewGuid().ToString("N"),
            OwnerUserId = ownerUserId,
            PlateNumber = $"沪A{Guid.NewGuid().ToString("N")[..5]}",
            PlateNumberNormalized = $"沪A{Guid.NewGuid().ToString("N")[..5]}",
            VehicleType = VehicleType.Flatbed,
            VehicleLength = 9.6m,
            LoadWeight = 10m,
            VehicleStatus = VehicleStatus.Normal,
            AuditStatus = VehicleAuditStatus.Approved,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Vehicles.Add(vehicle);
        await dbContext.SaveChangesAsync();

        return vehicle.Id;
    }

    private static async Task<long> CreateQuotationAsync(
        CityRelayDbContext dbContext,
        long freightId,
        long driverId,
        long vehicleId,
        int freightVersion,
        QuotationStatus quotationStatus = QuotationStatus.PendingShipperConfirmation)
    {
        var now = DateTime.UtcNow;

        var quotation = new Quotation
        {
            QuotationNo = Guid.NewGuid().ToString("N"),
            FreightId = freightId,
            DriverId = driverId,
            VehicleId = vehicleId,
            FreightVersion = freightVersion,
            QuotationAmount = 2000m,
            CurrencyCode = "CNY",
            QuotationStatus = quotationStatus,
            NegotiationRound = 0,
            SubmittedAt = now,
            VehiclePlateNumberSnapshot = "沪A12345",
            VehicleTypeSnapshot = VehicleType.Flatbed,
            VehicleLengthSnapshot = 9.6m,
            VehicleLoadWeightSnapshot = 10m,
            IsActive = quotationStatus is QuotationStatus.PendingShipperConfirmation
                or QuotationStatus.Negotiating,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Quotations.Add(quotation);
        await dbContext.SaveChangesAsync();

        return quotation.Id;
    }

    [TestMethod]
    public async Task Update_WhenQuoteConditionChanged_ShouldInvalidateOldQuotation()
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
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "司机用户");

        var driverId = await FreightTestHelper.CreateDriverAsync(
            dbContext,
            driverUserId);

        var vehicleId = await CreateVehicleAsync(dbContext, driverUserId);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            freightVersion: 1);

        var quotationId = await CreateQuotationAsync(
            dbContext,
            freightId,
            driverId,
            vehicleId,
            freightVersion: 1);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        var update = new UpdateFreightRequest
        {
            FreightTitle = "上海到北京钢材运输",
            CargoName = "改后货物",
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            LoadingTimeType = FreightLoadingTimeType.Negotiable,
            PricingType = FreightPricingType.DriverQuotation,
            VisibilityType = FreightVisibilityType.Public,
            RowVersion = rowVersion
        };

        await service.UpdateAsync(publisherId, freightId, update);

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(2, freight.FreightVersion);

        var quotation = await dbContext.Quotations
            .SingleAsync(x => x.Id == quotationId);

        Assert.AreEqual(QuotationStatus.Invalidated, quotation.QuotationStatus);
        Assert.IsFalse(quotation.IsActive);
        Assert.IsNotNull(quotation.InvalidatedAt);
    }

    [TestMethod]
    public async Task Update_WhenQuoteConditionChanged_ShouldWriteQuotationHistory()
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
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "司机用户");

        var driverId = await FreightTestHelper.CreateDriverAsync(
            dbContext,
            driverUserId);

        var vehicleId = await CreateVehicleAsync(dbContext, driverUserId);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            freightVersion: 1);

        var quotationId = await CreateQuotationAsync(
            dbContext,
            freightId,
            driverId,
            vehicleId,
            freightVersion: 1);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        var update = new UpdateFreightRequest
        {
            FreightTitle = "上海到北京钢材运输",
            CargoName = "改后货物",
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            LoadingTimeType = FreightLoadingTimeType.Negotiable,
            PricingType = FreightPricingType.DriverQuotation,
            VisibilityType = FreightVisibilityType.Public,
            RowVersion = rowVersion
        };

        await service.UpdateAsync(publisherId, freightId, update);

        dbContext.ChangeTracker.Clear();

        var record = await dbContext.QuotationRecords
            .SingleAsync(x => x.QuotationId == quotationId);

        Assert.AreEqual(
            QuotationActionType.SystemInvalidated,
            record.ActionType);
        Assert.AreEqual(OperatorType.System, record.OperatorType);
        Assert.AreEqual(1, record.SequenceNumber);
        Assert.AreEqual(1, record.FreightVersion);
        Assert.AreEqual(
            (byte)QuotationStatus.PendingShipperConfirmation,
            record.PreviousStatus);
        Assert.AreEqual(
            (byte)QuotationStatus.Invalidated,
            record.CurrentStatus);
    }

    [TestMethod]
    public async Task Update_WhenOnlyTitleChanged_ShouldKeepQuotationActive()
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
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "司机用户");

        var driverId = await FreightTestHelper.CreateDriverAsync(
            dbContext,
            driverUserId);

        var vehicleId = await CreateVehicleAsync(dbContext, driverUserId);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            freightVersion: 1);

        var quotationId = await CreateQuotationAsync(
            dbContext,
            freightId,
            driverId,
            vehicleId,
            freightVersion: 1);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        var update = new UpdateFreightRequest
        {
            FreightTitle = "只改标题",
            CargoName = "钢材",
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            LoadingTimeType = FreightLoadingTimeType.Negotiable,
            PricingType = FreightPricingType.DriverQuotation,
            VisibilityType = FreightVisibilityType.Public,
            RowVersion = rowVersion
        };

        await service.UpdateAsync(publisherId, freightId, update);

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(1, freight.FreightVersion);

        var quotation = await dbContext.Quotations
            .SingleAsync(x => x.Id == quotationId);

        Assert.AreEqual(
            QuotationStatus.PendingShipperConfirmation,
            quotation.QuotationStatus);
        Assert.IsTrue(quotation.IsActive);

        Assert.AreEqual(
            0,
            await dbContext.QuotationRecords.CountAsync(
                x => x.QuotationId == quotationId));
    }

    [TestMethod]
    public async Task Update_WhenNegotiatingQuotation_ShouldAlsoBeInvalidated()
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
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "司机用户");

        var driverId = await FreightTestHelper.CreateDriverAsync(
            dbContext,
            driverUserId);

        var vehicleId = await CreateVehicleAsync(dbContext, driverUserId);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            freightVersion: 1);

        var quotationId = await CreateQuotationAsync(
            dbContext,
            freightId,
            driverId,
            vehicleId,
            freightVersion: 1,
            quotationStatus: QuotationStatus.Negotiating);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        var update = new UpdateFreightRequest
        {
            FreightTitle = "上海到北京钢材运输",
            CargoName = "改后货物",
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            LoadingTimeType = FreightLoadingTimeType.Negotiable,
            PricingType = FreightPricingType.DriverQuotation,
            VisibilityType = FreightVisibilityType.Public,
            RowVersion = rowVersion
        };

        await service.UpdateAsync(publisherId, freightId, update);

        dbContext.ChangeTracker.Clear();

        var quotation = await dbContext.Quotations
            .SingleAsync(x => x.Id == quotationId);

        Assert.AreEqual(QuotationStatus.Invalidated, quotation.QuotationStatus);
        Assert.IsFalse(quotation.IsActive);

        var record = await dbContext.QuotationRecords
            .SingleAsync(x => x.QuotationId == quotationId);

        Assert.AreEqual(
            (byte)QuotationStatus.Negotiating,
            record.PreviousStatus);
    }

    [TestMethod]
    public async Task Update_WhenFreightDealed_ShouldRejectModification()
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
            freightStatus: FreightStatus.Dealed,
            auditStatus: FreightAuditStatus.Approved);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        var update = new UpdateFreightRequest
        {
            FreightTitle = "上海到北京钢材运输",
            CargoName = "改后货物",
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            LoadingTimeType = FreightLoadingTimeType.Negotiable,
            PricingType = FreightPricingType.DriverQuotation,
            VisibilityType = FreightVisibilityType.Public,
            RowVersion = rowVersion
        };

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.UpdateAsync(publisherId, freightId, update));
    }
}
