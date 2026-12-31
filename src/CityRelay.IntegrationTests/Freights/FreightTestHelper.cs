using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.IntegrationTests.Freights;

/// <summary>
/// 货源模块集成测试共享辅助方法。
/// </summary>
internal static class FreightTestHelper
{
    public static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname = "货源测试用户",
        UserStatus userStatus = UserStatus.Normal)
    {
        var now = DateTime.UtcNow;

        var user = new User
        {
            UserNo = Guid.NewGuid().ToString("N"),
            Nickname = nickname,
            UserStatus = userStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        return user.Id;
    }

    public static async Task<long> CreateDriverAsync(
        CityRelayDbContext dbContext,
        long userId,
        DriverStatus driverStatus = DriverStatus.Normal,
        DriverAuditStatus auditStatus = DriverAuditStatus.Approved)
    {
        var now = DateTime.UtcNow;

        var driver = new Driver
        {
            DriverNo = Guid.NewGuid().ToString("N"),
            UserId = userId,
            DriverName = "李四",
            DriverStatus = driverStatus,
            AuditStatus = auditStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Drivers.Add(driver);
        await dbContext.SaveChangesAsync();

        return driver.Id;
    }

    public static async Task<byte[]> GetRowVersionAsync(
        CityRelayDbContext dbContext,
        long freightId)
    {
        return await dbContext.Freights
            .AsNoTracking()
            .Where(x => x.Id == freightId)
            .Select(x => x.RowVersion)
            .SingleAsync();
    }

    public static async Task<long> CreateFileAsync(
        CityRelayDbContext dbContext,
        long uploadedByUserId,
        FileCategory fileCategory = FileCategory.FreightImage,
        FileStatus fileStatus = FileStatus.Active)
    {
        var now = DateTime.UtcNow;

        var file = new FileRecord
        {
            FileNo = Guid.NewGuid().ToString("N"),
            OriginalFileName = "freight.jpg",
            StoredFileName = $"{Guid.NewGuid():N}.jpg",
            StorageProvider = FileStorageProvider.LocalFileSystem,
            StorageContainer = "test",
            StoragePath = $"freights/{Guid.NewGuid():N}.jpg",
            FileExtension = ".jpg",
            ContentType = "image/jpeg",
            FileSize = 1024,
            FileHash = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32),
            FileCategory = fileCategory,
            FileStatus = fileStatus,
            UploadedByUserId = uploadedByUserId,
            UploadedAt = now,

            // 必须遵守 CK_FileRecords_DeletedAt 约束。
            DeletedAt = fileStatus == FileStatus.Deleted ? now : null,

            CreatedAt = now
        };

        dbContext.FileRecords.Add(file);
        await dbContext.SaveChangesAsync();

        return file.Id;
    }

    /// <summary>
    /// 直接写入一条货源记录，用于构造特定状态。
    /// </summary>
    public static async Task<long> CreateFreightAsync(
        CityRelayDbContext dbContext,
        long publisherUserId,
        FreightStatus freightStatus = FreightStatus.Draft,
        FreightAuditStatus auditStatus = FreightAuditStatus.NotSubmitted,
        FreightVisibilityType visibilityType = FreightVisibilityType.Public,
        int freightVersion = 1,
        DateTime? expiresAt = null,
        DateTime? publishedAt = null,
        string? cargoType = null)
    {
        var now = DateTime.UtcNow;

        var freight = new Freight
        {
            FreightNo = Guid.NewGuid().ToString("N"),
            PublisherUserId = publisherUserId,
            FreightTitle = "测试货源",
            CargoName = "钢材",
            CargoType = cargoType,
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            LoadingTimeType = FreightLoadingTimeType.Negotiable,
            PricingType = FreightPricingType.DriverQuotation,
            CurrencyCode = "CNY",
            VisibilityType = visibilityType,
            FreightStatus = freightStatus,
            AuditStatus = auditStatus,
            FreightVersion = freightVersion,
            PublishedAt = publishedAt,
            ExpiresAt = expiresAt,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Freights.Add(freight);
        await dbContext.SaveChangesAsync();

        return freight.Id;
    }

    public static CreateFreightRequest CreateRequest(
        string? originAddress = null,
        string? loadingContactPhone = null,
        FreightPricingType pricingType = FreightPricingType.DriverQuotation,
        decimal? expectedPrice = null,
        FreightLoadingTimeType loadingTimeType =
            FreightLoadingTimeType.Negotiable,
        DateTime? loadingStartAt = null,
        DateTime? loadingEndAt = null,
        FreightVisibilityType visibilityType = FreightVisibilityType.Public,
        string? cargoType = null)
    {
        return new CreateFreightRequest
        {
            FreightTitle = "上海到北京钢材运输",
            CargoName = "钢材",
            CargoDescription = "10 吨钢材，需带吊装",
            CargoType = cargoType,
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            OriginDistrictCode = "110105",
            OriginAddress = originAddress,
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            DestinationAddress = "目的地仓库",
            LoadingContactName = "王五",
            LoadingContactPhone = loadingContactPhone,
            UnloadingContactName = "赵六",
            UnloadingContactPhone = "13900000001",
            LoadingTimeType = loadingTimeType,
            LoadingStartAt = loadingStartAt,
            LoadingEndAt = loadingEndAt,
            PricingType = pricingType,
            ExpectedPrice = expectedPrice,
            VisibilityType = visibilityType
        };
    }
}
