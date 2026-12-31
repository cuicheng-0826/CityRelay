using CityRelay.Application.Freights.Models;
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
/// 货源档案管理服务集成测试（DB06）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class FreightManagementServiceTests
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

    [TestMethod]
    public async Task Create_ShouldGenerateUniqueNoAndInitialVersion()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await service.CreateAsync(
            userId,
            FreightTestHelper.CreateRequest());

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.IsFalse(string.IsNullOrWhiteSpace(freight.FreightNo));
        Assert.AreEqual(userId, freight.PublisherUserId);
        Assert.AreEqual(1, freight.FreightVersion);
        Assert.AreEqual(FreightStatus.Draft, freight.FreightStatus);
        Assert.AreEqual(FreightAuditStatus.NotSubmitted, freight.AuditStatus);
        Assert.AreEqual("CNY", freight.CurrencyCode);
    }

    [TestMethod]
    public async Task Create_ShouldEncryptSensitiveFieldsAndNotStorePlaintext()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        const string plainAddress = "上海市浦东新区世纪大道100号";
        const string plainPhone = "13800001234";

        var freightId = await service.CreateAsync(
            userId,
            FreightTestHelper.CreateRequest(
                originAddress: plainAddress,
                loadingContactPhone: plainPhone));

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.IsNotNull(freight.OriginAddressCiphertext);
        Assert.IsNotNull(freight.LoadingContactPhoneCiphertext);

        var rawText = System.Text.Encoding.UTF8.GetString(
            freight.OriginAddressCiphertext ?? []);

        Assert.IsFalse(rawText.Contains(plainAddress));

        // 货主本人可见解密后的明文。
        var dto = await service.GetOwnFreightAsync(userId, freightId);

        Assert.IsNotNull(dto);
        Assert.AreEqual(plainAddress, dto.OriginAddress);
        Assert.AreEqual(plainPhone, dto.LoadingContactPhone);
    }

    [TestMethod]
    public async Task Create_WhenWeightHasNoUnit_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var request = FreightTestHelper.CreateRequest();
        request = new CreateFreightRequest
        {
            FreightTitle = request.FreightTitle,
            CargoName = request.CargoName,
            OriginProvinceCode = request.OriginProvinceCode,
            OriginCityCode = request.OriginCityCode,
            DestinationProvinceCode = request.DestinationProvinceCode,
            DestinationCityCode = request.DestinationCityCode,
            LoadingTimeType = request.LoadingTimeType,
            PricingType = request.PricingType,
            VisibilityType = request.VisibilityType,
            Weight = 10m,
            WeightUnit = null
        };

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.CreateAsync(userId, request));
    }

    [TestMethod]
    public async Task Create_WhenQuantityIsZero_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var request = FreightTestHelper.CreateRequest();
        request = new CreateFreightRequest
        {
            FreightTitle = request.FreightTitle,
            CargoName = request.CargoName,
            OriginProvinceCode = request.OriginProvinceCode,
            OriginCityCode = request.OriginCityCode,
            DestinationProvinceCode = request.DestinationProvinceCode,
            DestinationCityCode = request.DestinationCityCode,
            LoadingTimeType = request.LoadingTimeType,
            PricingType = request.PricingType,
            VisibilityType = request.VisibilityType,
            Quantity = 0m,
            QuantityUnit = 1
        };

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.CreateAsync(userId, request));
    }

    [TestMethod]
    public async Task Create_WhenOriginCityMissing_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var request = FreightTestHelper.CreateRequest();
        request = new CreateFreightRequest
        {
            FreightTitle = request.FreightTitle,
            CargoName = request.CargoName,
            OriginProvinceCode = request.OriginProvinceCode,
            OriginCityCode = string.Empty,
            DestinationProvinceCode = request.DestinationProvinceCode,
            DestinationCityCode = request.DestinationCityCode,
            LoadingTimeType = request.LoadingTimeType,
            PricingType = request.PricingType,
            VisibilityType = request.VisibilityType
        };

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.CreateAsync(userId, request));
    }

    [TestMethod]
    public async Task Create_WhenNegotiableWithTimeRange_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var start = new DateTime(2026, 12, 30, 8, 0, 0, DateTimeKind.Utc);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.CreateAsync(
                userId,
                FreightTestHelper.CreateRequest(
                    loadingTimeType: FreightLoadingTimeType.Negotiable,
                    loadingStartAt: start,
                    loadingEndAt: start.AddHours(2))));
    }

    [TestMethod]
    public async Task Create_WhenDriverQuotationWithPrice_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.CreateAsync(
                userId,
                FreightTestHelper.CreateRequest(
                    pricingType: FreightPricingType.DriverQuotation,
                    expectedPrice: 1000m)));
    }

    [TestMethod]
    public async Task Create_WhenFixedPricingWithoutPrice_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.CreateAsync(
                userId,
                FreightTestHelper.CreateRequest(
                    pricingType: FreightPricingType.Fixed,
                    expectedPrice: null)));
    }

    [TestMethod]
    public async Task Update_WhenQuoteConditionFieldChanged_ShouldIncrementVersion()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await service.CreateAsync(
            userId,
            FreightTestHelper.CreateRequest());

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        var update = new UpdateFreightRequest
        {
            FreightTitle = "上海到北京钢材运输",
            CargoName = "改后货物名称",
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            LoadingTimeType = FreightLoadingTimeType.Negotiable,
            PricingType = FreightPricingType.DriverQuotation,
            VisibilityType = FreightVisibilityType.Public,
            RowVersion = rowVersion
        };

        await service.UpdateAsync(userId, freightId, update);

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(2, freight.FreightVersion);
        Assert.AreEqual("改后货物名称", freight.CargoName);
        Assert.AreEqual(
            FreightAuditStatus.NotSubmitted,
            freight.AuditStatus);
    }

    [TestMethod]
    public async Task Update_WhenOnlyTitleChanged_ShouldNotIncrementVersion()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await service.CreateAsync(
            userId,
            FreightTestHelper.CreateRequest());

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        var update = new UpdateFreightRequest
        {
            FreightTitle = "改后的货源标题",
            CargoName = "钢材",
            CargoDescription = "10 吨钢材，需带吊装",
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            OriginDistrictCode = "110105",
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            LoadingTimeType = FreightLoadingTimeType.Negotiable,
            PricingType = FreightPricingType.DriverQuotation,
            VisibilityType = FreightVisibilityType.Public,
            RowVersion = rowVersion
        };

        await service.UpdateAsync(userId, freightId, update);

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(1, freight.FreightVersion);
        Assert.AreEqual("改后的货源标题", freight.FreightTitle);
    }

    [TestMethod]
    public async Task Update_ByNonOwner_ShouldThrowKeyNotFoundException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerId = await FreightTestHelper.CreateUserAsync(dbContext);
        var otherUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "他人");

        var freightId = await service.CreateAsync(
            ownerId,
            FreightTestHelper.CreateRequest());

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        var update = new UpdateFreightRequest
        {
            FreightTitle = "冒名修改",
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

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(() =>
            service.UpdateAsync(otherUserId, freightId, update));

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.AreEqual("上海到北京钢材运输", freight.FreightTitle);
    }

    [TestMethod]
    public async Task ChangeStatus_PauseAndResume_ShouldTransitionStatus()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            userId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await service.ChangeStatusAsync(
            userId,
            freightId,
            new ChangeFreightStatusRequest
            {
                TargetStatus = FreightStatus.Paused,
                RowVersion = rowVersion
            });

        dbContext.ChangeTracker.Clear();

        var paused = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(FreightStatus.Paused, paused.FreightStatus);

        var pausedVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await service.ChangeStatusAsync(
            userId,
            freightId,
            new ChangeFreightStatusRequest
            {
                TargetStatus = FreightStatus.Recruiting,
                RowVersion = pausedVersion
            });

        dbContext.ChangeTracker.Clear();

        var resumed = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(FreightStatus.Recruiting, resumed.FreightStatus);
    }

    [TestMethod]
    public async Task ChangeStatus_ToOffline_ShouldSucceed()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            userId,
            freightStatus: FreightStatus.Draft);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await service.ChangeStatusAsync(
            userId,
            freightId,
            new ChangeFreightStatusRequest
            {
                TargetStatus = FreightStatus.Offline,
                RowVersion = rowVersion
            });

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights.SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(FreightStatus.Offline, freight.FreightStatus);
    }

    [TestMethod]
    public async Task ChangeStatus_WhenNotExpired_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            userId,
            freightStatus: FreightStatus.Recruiting,
            auditStatus: FreightAuditStatus.Approved,
            expiresAt: DateTime.UtcNow.AddDays(10));

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ChangeStatusAsync(
                userId,
                freightId,
                new ChangeFreightStatusRequest
                {
                    TargetStatus = FreightStatus.Expired,
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task ChangeStatus_ToPendingAudit_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            userId,
            freightStatus: FreightStatus.Draft);

        dbContext.ChangeTracker.Clear();

        var rowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ChangeStatusAsync(
                userId,
                freightId,
                new ChangeFreightStatusRequest
                {
                    TargetStatus = FreightStatus.PendingAudit,
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task GetOwnFreights_ShouldReturnOnlyOwnFreights()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);
        var otherUserId = await FreightTestHelper.CreateUserAsync(
            dbContext,
            "他人");

        await service.CreateAsync(userId, FreightTestHelper.CreateRequest());
        await service.CreateAsync(
            otherUserId,
            FreightTestHelper.CreateRequest());

        dbContext.ChangeTracker.Clear();

        var page = await service.GetOwnFreightsAsync(userId, 1, 20);

        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(1, page.Items.Count);
    }

    [TestMethod]
    public async Task Update_WithStaleRowVersion_ShouldThrowConcurrencyException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await FreightTestHelper.CreateUserAsync(dbContext);

        var freightId = await service.CreateAsync(
            userId,
            FreightTestHelper.CreateRequest());

        dbContext.ChangeTracker.Clear();

        var staleRowVersion = await FreightTestHelper.GetRowVersionAsync(
            dbContext,
            freightId);

        // 先做一次合法修改，使版本推进。
        var firstUpdate = new UpdateFreightRequest
        {
            FreightTitle = "第一次修改",
            CargoName = "钢材",
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            LoadingTimeType = FreightLoadingTimeType.Negotiable,
            PricingType = FreightPricingType.DriverQuotation,
            VisibilityType = FreightVisibilityType.Public,
            RowVersion = staleRowVersion
        };

        await service.UpdateAsync(userId, freightId, firstUpdate);

        dbContext.ChangeTracker.Clear();

        var secondUpdate = new UpdateFreightRequest
        {
            FreightTitle = "第二次修改",
            CargoName = "钢材",
            OriginProvinceCode = "11",
            OriginCityCode = "1101",
            DestinationProvinceCode = "31",
            DestinationCityCode = "3101",
            LoadingTimeType = FreightLoadingTimeType.Negotiable,
            PricingType = FreightPricingType.DriverQuotation,
            VisibilityType = FreightVisibilityType.Public,
            RowVersion = staleRowVersion
        };

        await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(() =>
            service.UpdateAsync(userId, freightId, secondUpdate));
    }
}
