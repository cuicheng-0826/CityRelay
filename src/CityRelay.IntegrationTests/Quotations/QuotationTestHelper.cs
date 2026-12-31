using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Entities.Quotations;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.IntegrationTests.Quotations;

/// <summary>
/// 报价模块集成测试共享辅助方法。
/// </summary>
internal static class QuotationTestHelper
{
    /// <summary>
    /// 创建测试车辆。
    /// </summary>
    public static async Task<long> CreateVehicleAsync(
        CityRelayDbContext dbContext,
        long ownerUserId,
        VehicleStatus vehicleStatus = VehicleStatus.Normal,
        VehicleAuditStatus auditStatus = VehicleAuditStatus.Approved,
        string? plateNumber = null)
    {
        var now = DateTime.UtcNow;

        var vehicle = new Vehicle
        {
            VehicleNo = Guid.NewGuid().ToString("N"),
            OwnerUserId = ownerUserId,
            PlateNumber = plateNumber ?? "沪A12345",
            PlateNumberNormalized = (plateNumber ?? "沪A12345").ToUpperInvariant(),
            VehicleType = VehicleType.Tractor,
            VehicleLength = 13.5m,
            LoadWeight = 30m,
            VehicleStatus = vehicleStatus,
            AuditStatus = auditStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Vehicles.Add(vehicle);
        await dbContext.SaveChangesAsync();

        return vehicle.Id;
    }

    /// <summary>
    /// 创建司机车辆授权。
    /// </summary>
    public static async Task<long> CreateAuthorizationAsync(
        CityRelayDbContext dbContext,
        long driverId,
        long vehicleId,
        long authorizedByUserId,
        DateTime? startAt = null,
        DateTime? endAt = null)
    {
        var now = DateTime.UtcNow;

        var authorization = new DriverVehicle
        {
            DriverId = driverId,
            VehicleId = vehicleId,
            AuthorizationType = DriverVehicleAuthorizationType.OwnerAuthorized,
            AuthorizationStatus = DriverVehicleAuthorizationStatus.Active,
            StartAt = startAt ?? now.AddHours(-1),
            EndAt = endAt,
            AuthorizedByUserId = authorizedByUserId,
            CreatedAt = now
        };

        dbContext.DriverVehicles.Add(authorization);
        await dbContext.SaveChangesAsync();

        return authorization.Id;
    }

    /// <summary>
    /// 创建处于招募中且审核通过的货源。
    /// </summary>
    public static async Task<long> CreateRecruitingFreightAsync(
        CityRelayDbContext dbContext,
        long publisherUserId,
        FreightPricingType pricingType = FreightPricingType.DriverQuotation,
        decimal? expectedPrice = null,
        int freightVersion = 1,
        FreightVisibilityType visibilityType = FreightVisibilityType.Public)
    {
        var now = DateTime.UtcNow;

        var freight = new Freight
        {
            FreightNo = Guid.NewGuid().ToString("N"),
            PublisherUserId = publisherUserId,
            FreightTitle = "上海到北京钢材运输",
            CargoName = "钢材",
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            LoadingTimeType = FreightLoadingTimeType.Negotiable,
            PricingType = pricingType,
            ExpectedPrice = expectedPrice,
            CurrencyCode = "CNY",
            VisibilityType = visibilityType,
            FreightStatus = FreightStatus.Recruiting,
            AuditStatus = FreightAuditStatus.Approved,
            FreightVersion = freightVersion,
            PublishedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Freights.Add(freight);
        await dbContext.SaveChangesAsync();

        return freight.Id;
    }

    /// <summary>
    /// 直接写入一条报价记录，用于构造特定状态。
    /// </summary>
    public static async Task<long> CreateQuotationAsync(
        CityRelayDbContext dbContext,
        long freightId,
        long driverId,
        long vehicleId,
        int freightVersion = 1,
        decimal quotationAmount = 1200.00m,
        QuotationStatus status = QuotationStatus.PendingShipperConfirmation,
        bool isActive = true,
        int negotiationRound = 0)
    {
        var now = DateTime.UtcNow;

        var quotation = new Quotation
        {
            QuotationNo = $"Q{now:yyyyMMddHHmmss}"
                          + $"{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}",
            FreightId = freightId,
            DriverId = driverId,
            VehicleId = vehicleId,
            FreightVersion = freightVersion,
            QuotationAmount = quotationAmount,
            CurrencyCode = "CNY",
            QuotationStatus = status,
            NegotiationRound = negotiationRound,
            SubmittedAt = now,
            IsActive = isActive,
            VehiclePlateNumberSnapshot = "沪A12345",
            VehicleTypeSnapshot = VehicleType.Tractor,
            VehicleLengthSnapshot = 13.5m,
            VehicleLoadWeightSnapshot = 30m,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Quotations.Add(quotation);
        await dbContext.SaveChangesAsync();

        return quotation.Id;
    }

    /// <summary>
    /// 读取报价当前状态。
    /// </summary>
    public static async Task<Quotation> GetQuotationAsync(
        CityRelayDbContext dbContext,
        long quotationId)
    {
        dbContext.ChangeTracker.Clear();

        return await dbContext.Quotations
            .SingleAsync(x => x.Id == quotationId);
    }

    /// <summary>
    /// 创建司机档案（含通过审核与必要证件）。
    /// </summary>
    public static async Task<long> CreateQualifiedDriverAsync(
        CityRelayDbContext dbContext,
        long userId)
    {
        var now = DateTime.UtcNow;

        var driver = new Driver
        {
            DriverNo = Guid.NewGuid().ToString("N"),
            UserId = userId,
            DriverName = "报价司机",
            DriverStatus = DriverStatus.Normal,
            AuditStatus = DriverAuditStatus.Approved,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Drivers.Add(driver);
        await dbContext.SaveChangesAsync();

        await CreateCertificatesAsync(dbContext, driver.Id);

        return driver.Id;
    }

    /// <summary>
    /// 为司机创建审核通过且在有效期内的必要证件。
    /// 一期必备证件为身份证与驾驶证。
    /// </summary>
    public static async Task CreateCertificatesAsync(
        CityRelayDbContext dbContext,
        long driverId)
    {
        var now = DateTime.UtcNow;

        foreach (var certificateType in new[]
                 {
                     DriverCertificateType.IdentityCard,
                     DriverCertificateType.DrivingLicense
                 })
        {
            var certificate = new DriverCertificate
            {
                CertificateNo = Guid.NewGuid().ToString("N"),
                DriverId = driverId,
                CertificateType = certificateType,
                CertificateStatus = DriverCertificateStatus.Approved,
                IssueDate = DateOnly.FromDateTime(now.AddYears(-1)),
                ExpiryDate = DateOnly.FromDateTime(now.AddYears(5)),
                IsCurrent = true,
                CreatedAt = now,
                UpdatedAt = now
            };

            dbContext.DriverCertificates.Add(certificate);
        }

        await dbContext.SaveChangesAsync();
    }
}
