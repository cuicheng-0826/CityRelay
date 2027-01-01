using CityRelay.Application.Common;
using CityRelay.Application.Deals;
using CityRelay.Application.Quotations;
using CityRelay.Application.Quotations.Models;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Configs;
using CityRelay.Infrastructure.Services.Deals;
using CityRelay.Infrastructure.Services.Drivers;
using CityRelay.Infrastructure.Services.Quotations;
using CityRelay.Infrastructure.Services.Vehicles;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Quotations;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.IntegrationTests.Deals;

/// <summary>
/// 成交模块集成测试共享辅助方法。
/// </summary>
internal static class DealTestHelper
{
    /// <summary>
    /// 已生成有效成交的测试场景。
    /// </summary>
    public sealed class DealScenario
    {
        public long PublisherUserId { get; init; }

        public long DriverUserId { get; init; }

        public long DriverId { get; init; }

        public long VehicleId { get; init; }

        public long FreightId { get; init; }

        public long QuotationId { get; init; }

        public long DealId { get; init; }
    }

    /// <summary>
    /// 创建报价管理服务。
    /// </summary>
    public static IQuotationManagementService CreateQuotationService(
        CityRelayDbContext dbContext,
        IRequestContext? requestContext = null)
    {
        return new QuotationManagementService(
            dbContext,
            new DriverQualificationService(dbContext),
            new DriverVehicleAuthorizationService(dbContext),
            new QuotationRecordWriter(dbContext),
            new FreightDealWriter(dbContext),
            new AuditLogWriter(dbContext, requestContext ?? new TestRequestContext()));
    }

    /// <summary>
    /// 创建成交服务。
    /// </summary>
    public static IFreightDealService CreateDealService(
        CityRelayDbContext dbContext,
        IRequestContext? requestContext = null)
    {
        return new FreightDealService(
            dbContext,
            new FreightDealWriter(dbContext),
            new AuditLogWriter(dbContext, requestContext ?? new TestRequestContext()),
            new SystemConfigurationReader(dbContext));
    }

    /// <summary>
    /// 开启成交解除人工审核开关（写入配置 true）。
    /// 未调用时按默认关闭（申请解除后自动确认解除）处理。
    /// </summary>
    public static async Task EnableDealCloseManualAuditAsync(
        CityRelayDbContext dbContext)
    {
        var now = DateTime.UtcNow;

        dbContext.SystemConfigurations.Add(
            new Domain.Entities.Infrastructure.SystemConfiguration
            {
                ConfigKey = SystemConfigurationReader.DealCloseManualAuditKey,
                ConfigValue = "true",
                ConfigGroup = "AUDIT",
                ConfigDescription = "成交解除人工审核开关",
                IsEnabled = true,
                CreatedAt = now,
                UpdatedAt = now
            });

        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();
    }

    /// <summary>
    /// 创建平台管理员账户（持有启用状态的 PLATFORM_ADMIN 角色及其默认权限）。
    /// </summary>
    public static Task<long> CreateAdministratorAsync(
        CityRelayDbContext dbContext,
        UserStatus userStatus = UserStatus.Normal)
    {
        return Rbac.RbacTestHelper.CreateAdminAsync(
            dbContext,
            "平台管理员",
            userStatus);
    }

    /// <summary>
    /// 通过完整业务路径生成一条有效成交。
    /// </summary>
    public static async Task<DealScenario> CreateActiveDealAsync(
        CityRelayDbContext dbContext,
        decimal amount = 1200.00m,
        IRequestContext? requestContext = null,
        string? plateNumber = null)
    {
        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        var driverId = await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId, plateNumber: plateNumber);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var quotationService = CreateQuotationService(dbContext, requestContext);

        var quotation = await quotationService.SubmitAsync(
            driverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = vehicleId,
                QuotationAmount = amount
            });

        await quotationService.AcceptAsync(publisherId, quotation.Id);

        dbContext.ChangeTracker.Clear();

        var deal = await dbContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.QuotationId == quotation.Id);

        return new DealScenario
        {
            PublisherUserId = publisherId,
            DriverUserId = driverUserId,
            DriverId = driverId,
            VehicleId = vehicleId,
            FreightId = freightId,
            QuotationId = quotation.Id,
            DealId = deal.Id
        };
    }

    /// <summary>
    /// 为指定货源再创建一名具备报价资格的司机及其车辆。
    /// </summary>
    public static async Task<(long DriverUserId, long DriverId, long VehicleId)>
        CreateAnotherQualifiedDriverAsync(
            CityRelayDbContext dbContext)
    {
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "第二名司机");
        var driverId = await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext,
            driverUserId,
            plateNumber: $"沪B{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}");

        return (driverUserId, driverId, vehicleId);
    }

    /// <summary>
    /// 读取成交当前状态，同时清空变更跟踪。
    /// </summary>
    public static async Task<Domain.Entities.Deals.FreightDeal> GetDealAsync(
        CityRelayDbContext dbContext,
        long dealId)
    {
        dbContext.ChangeTracker.Clear();

        return await dbContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.Id == dealId);
    }

    /// <summary>
    /// 读取成交当前状态（跟踪实体）。
    /// </summary>
    public static async Task<Domain.Entities.Deals.FreightDeal> LoadDealAsync(
        CityRelayDbContext dbContext,
        long dealId)
    {
        dbContext.ChangeTracker.Clear();

        return await dbContext.FreightDeals
            .SingleAsync(x => x.Id == dealId);
    }
}
