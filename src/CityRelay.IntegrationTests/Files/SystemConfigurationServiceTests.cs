using CityRelay.Application.Common;
using CityRelay.Application.Configs;
using CityRelay.Application.Configs.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Configs;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Files;

/// <summary>
/// 系统配置管理服务集成测试（DB13）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class SystemConfigurationServiceTests
{
    private const string TraceId = "trace-config-test";

    [TestMethod]
    public async Task Create_ByAdmin_ShouldPersistAndWriteAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await FileTestHelper.CreateUserAsync(dbContext, "管理员");
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            adminId,
            PlatformRoleCodes.PlatformAdmin);

        var service = CreateService(dbContext);

        var result = await service.CreateAsync(
            adminId,
            new CreateSystemConfigurationRequest
            {
                ConfigKey = "FREIGHT_PAGE_SIZE",
                ConfigValue = "20",
                ConfigGroup = "FREIGHT",
                ConfigDescription = "货源列表分页大小",
                IsEnabled = true
            });

        Assert.IsTrue(result.Id > 0);
        Assert.AreEqual("FREIGHT_PAGE_SIZE", result.ConfigKey);
        Assert.AreEqual("20", result.ConfigValue);
        Assert.AreEqual("FREIGHT", result.ConfigGroup);
        Assert.AreEqual("货源列表分页大小", result.ConfigDescription);
        Assert.IsTrue(result.IsEnabled);
        Assert.AreEqual(adminId, result.UpdatedByUserId);
        Assert.IsTrue(result.RowVersion.Length > 0);

        dbContext.ChangeTracker.Clear();

        var entity = await dbContext.SystemConfigurations
            .AsNoTracking()
            .SingleAsync(x => x.Id == result.Id);

        Assert.AreEqual("FREIGHT_PAGE_SIZE", entity.ConfigKey);
        Assert.AreEqual(adminId, entity.UpdatedByUserId);
        Assert.IsTrue(entity.CreatedAt > DateTime.UtcNow.AddMinutes(-5));
        Assert.AreEqual(entity.CreatedAt, entity.UpdatedAt);

        var audit = await dbContext.AuditLogs.AsNoTracking().SingleAsync();
        Assert.AreEqual(TraceId, audit.TraceId);
        Assert.AreEqual(AuditLogCodes.Modules.SystemConfig, audit.ModuleCode);
        Assert.AreEqual(AuditLogCodes.Actions.ConfigCreate, audit.ActionCode);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.SystemConfig, audit.ResourceType);
        Assert.AreEqual("FREIGHT_PAGE_SIZE", audit.ResourceId);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, audit.ActorType);
        Assert.AreEqual(adminId, audit.ActorUserId);
        Assert.AreEqual(AuditActionResult.Success, audit.ActionResult);
    }

    [TestMethod]
    public async Task Create_ByNonAdminOrAuditor_ShouldBeRejectedAndAudited()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var normalId = await FileTestHelper.CreateUserAsync(dbContext, "普通用户");
        var auditorId = await FileTestHelper.CreateUserAsync(dbContext, "审核员");
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            auditorId,
            PlatformRoleCodes.PlatformAuditor);

        var service = CreateService(dbContext);
        var request = new CreateSystemConfigurationRequest
        {
            ConfigKey = "FREIGHT_PAGE_SIZE",
            ConfigValue = "20",
            ConfigGroup = "FREIGHT"
        };

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.CreateAsync(normalId, request));
        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.CreateAsync(auditorId, request));

        Assert.AreEqual(0, await dbContext.SystemConfigurations.CountAsync());

        var failureAudits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Failure)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, failureAudits.Count);
        Assert.AreEqual(normalId, failureAudits[0].ActorUserId);
        Assert.AreEqual(AuditOperatorType.NormalUser, failureAudits[0].ActorType);
        Assert.AreEqual(auditorId, failureAudits[1].ActorUserId);
        Assert.AreEqual(AuditLogCodes.Actions.ConfigCreate, failureAudits[0].ActionCode);
    }

    [TestMethod]
    public async Task Create_DuplicateKey_ShouldBeRejectedAndAudited()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await CreateAdminAsync(dbContext);
        var service = CreateService(dbContext);

        await service.CreateAsync(
            adminId,
            new CreateSystemConfigurationRequest
            {
                ConfigKey = "FREIGHT_PAGE_SIZE",
                ConfigValue = "20",
                ConfigGroup = "FREIGHT"
            });

        var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateAsync(
                adminId,
                new CreateSystemConfigurationRequest
                {
                    ConfigKey = "FREIGHT_PAGE_SIZE",
                    ConfigValue = "50",
                    ConfigGroup = "FREIGHT"
                }));

        StringAssert.Contains(exception.Message, "已存在");
        Assert.AreEqual(1, await dbContext.SystemConfigurations.CountAsync());

        var existing = await dbContext.SystemConfigurations
            .AsNoTracking()
            .SingleAsync();

        Assert.AreEqual("20", existing.ConfigValue);

        var failureAudit = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Failure)
            .SingleAsync();

        Assert.AreEqual(AuditLogCodes.Actions.ConfigCreate, failureAudit.ActionCode);
        Assert.AreEqual("FREIGHT_PAGE_SIZE", failureAudit.ResourceId);
    }

    [TestMethod]
    public async Task Create_SecretKeyOrValue_ShouldBeRejectedAndAudited()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await CreateAdminAsync(dbContext);
        var service = CreateService(dbContext);

        var keyException = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateAsync(
                adminId,
                new CreateSystemConfigurationRequest
                {
                    ConfigKey = "DB_PASSWORD",
                    ConfigValue = "abc",
                    ConfigGroup = "DB"
                }));

        Assert.AreEqual("禁止在系统配置中保存秘密凭据。", keyException.Message);

        var valueException = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateAsync(
                adminId,
                new CreateSystemConfigurationRequest
                {
                    ConfigKey = "DB_SETTINGS",
                    ConfigValue = "Server=localhost;Password=abc",
                    ConfigGroup = "DB"
                }));

        Assert.AreEqual("禁止在系统配置中保存秘密凭据。", valueException.Message);

        Assert.AreEqual(0, await dbContext.SystemConfigurations.CountAsync());

        var failureAudits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Failure)
            .ToListAsync();

        Assert.AreEqual(2, failureAudits.Count);
        Assert.IsTrue(failureAudits.All(x => x.ResourceId is null));
    }

    [TestMethod]
    public async Task Update_ShouldPersistAuditAndEnforceRowVersion()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await CreateAdminAsync(dbContext);
        var service = CreateService(dbContext);

        var created = await service.CreateAsync(
            adminId,
            new CreateSystemConfigurationRequest
            {
                ConfigKey = "FREIGHT_PAGE_SIZE",
                ConfigValue = "20",
                ConfigGroup = "FREIGHT",
                ConfigDescription = "初始说明",
                IsEnabled = true
            });

        var updated = await service.UpdateAsync(
            adminId,
            created.Id,
            new UpdateSystemConfigurationRequest
            {
                RowVersion = created.RowVersion,
                ConfigValue = "50",
                ConfigGroup = "FREIGHT",
                ConfigDescription = "更新说明",
                IsEnabled = false
            });

        Assert.AreEqual("50", updated.ConfigValue);
        Assert.AreEqual("更新说明", updated.ConfigDescription);
        Assert.IsFalse(updated.IsEnabled);
        Assert.AreEqual(adminId, updated.UpdatedByUserId);
        Assert.IsTrue(updated.UpdatedAt >= created.UpdatedAt);
        CollectionAssert.AreNotEqual(created.RowVersion, updated.RowVersion);

        var staleException = await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(
            () => service.UpdateAsync(
                adminId,
                created.Id,
                new UpdateSystemConfigurationRequest
                {
                    RowVersion = created.RowVersion,
                    ConfigValue = "999",
                    ConfigGroup = "FREIGHT",
                    ConfigDescription = "过期修改",
                    IsEnabled = true
                }));

        Assert.IsNotNull(staleException);

        await using var verifyContext = testDb.CreateDbContext();

        var persisted = await verifyContext.SystemConfigurations
            .AsNoTracking()
            .SingleAsync(x => x.Id == created.Id);

        Assert.AreEqual("50", persisted.ConfigValue);
        Assert.IsFalse(persisted.IsEnabled);

        var updateAudits = await verifyContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ModuleCode == AuditLogCodes.Modules.SystemConfig &&
                        x.ActionCode == AuditLogCodes.Actions.ConfigUpdate)
            .ToListAsync();

        Assert.AreEqual(1, updateAudits.Count);
        Assert.AreEqual(AuditActionResult.Success, updateAudits[0].ActionResult);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, updateAudits[0].ActorType);
        Assert.AreEqual("FREIGHT_PAGE_SIZE", updateAudits[0].ResourceId);
    }

    [TestMethod]
    public async Task Update_SecretValue_ShouldBeRejectedAndAudited()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await CreateAdminAsync(dbContext);
        var service = CreateService(dbContext);

        var created = await service.CreateAsync(
            adminId,
            new CreateSystemConfigurationRequest
            {
                ConfigKey = "FREIGHT_PAGE_SIZE",
                ConfigValue = "20",
                ConfigGroup = "FREIGHT"
            });

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.UpdateAsync(
                adminId,
                created.Id,
                new UpdateSystemConfigurationRequest
                {
                    RowVersion = created.RowVersion,
                    ConfigValue = "password=abc123",
                    ConfigGroup = "FREIGHT",
                    IsEnabled = true
                }));

        await using var verifyContext = testDb.CreateDbContext();

        var persisted = await verifyContext.SystemConfigurations
            .AsNoTracking()
            .SingleAsync(x => x.Id == created.Id);

        Assert.AreEqual("20", persisted.ConfigValue);
        Assert.IsTrue(persisted.IsEnabled);

        var failureAudit = await verifyContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.ConfigUpdate &&
                        x.ActionResult == AuditActionResult.Failure)
            .SingleAsync();

        Assert.AreEqual("FREIGHT_PAGE_SIZE", failureAudit.ResourceId);
    }

    [TestMethod]
    public async Task Update_ByNonAdmin_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await CreateAdminAsync(dbContext);
        var normalId = await FileTestHelper.CreateUserAsync(dbContext, "普通用户");
        var auditorId = await FileTestHelper.CreateUserAsync(dbContext, "审核员");
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            auditorId,
            PlatformRoleCodes.PlatformAuditor);

        var service = CreateService(dbContext);
        var created = await service.CreateAsync(
            adminId,
            new CreateSystemConfigurationRequest
            {
                ConfigKey = "FREIGHT_PAGE_SIZE",
                ConfigValue = "20",
                ConfigGroup = "FREIGHT"
            });

        var update = new UpdateSystemConfigurationRequest
        {
            RowVersion = created.RowVersion,
            ConfigValue = "50",
            ConfigGroup = "FREIGHT",
            IsEnabled = true
        };

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.UpdateAsync(normalId, created.Id, update));
        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.UpdateAsync(auditorId, created.Id, update));

        var persisted = await dbContext.SystemConfigurations
            .AsNoTracking()
            .SingleAsync(x => x.Id == created.Id);

        Assert.AreEqual("20", persisted.ConfigValue);
    }

    [TestMethod]
    public async Task GetAndList_ShouldRequireSystemConfigManagePermission_AndSupportFilters()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await CreateAdminAsync(dbContext);
        var auditorId = await FileTestHelper.CreateUserAsync(dbContext, "审核员");
        var normalId = await FileTestHelper.CreateUserAsync(dbContext, "普通用户");
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            auditorId,
            PlatformRoleCodes.PlatformAuditor);

        var service = CreateService(dbContext);

        var first = await service.CreateAsync(adminId, new CreateSystemConfigurationRequest
        {
            ConfigKey = "FREIGHT_PAGE_SIZE",
            ConfigValue = "20",
            ConfigGroup = "FREIGHT",
            ConfigDescription = "货源分页大小",
            IsEnabled = true
        });
        await service.CreateAsync(adminId, new CreateSystemConfigurationRequest
        {
            ConfigKey = "SYSTEM_AUTO_AUDIT",
            ConfigValue = "false",
            ConfigGroup = "SYSTEM",
            IsEnabled = false
        });
        await service.CreateAsync(adminId, new CreateSystemConfigurationRequest
        {
            ConfigKey = "FREIGHT_MAX_UPLOAD",
            ConfigValue = "10",
            ConfigGroup = "FREIGHT",
            ConfigDescription = "上传大小上限",
            IsEnabled = true
        });

        var adminDetail = await service.GetAsync(adminId, first.Id);
        Assert.AreEqual("FREIGHT_PAGE_SIZE", adminDetail.ConfigKey);

        // 默认映射下平台审核员不含 SYSTEM_CONFIG_MANAGE，配置查询被拒绝。
        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetAsync(auditorId, first.Id));
        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetListAsync(auditorId, new SystemConfigurationQueryRequest()));

        var all = await service.GetListAsync(
            adminId,
            new SystemConfigurationQueryRequest());

        Assert.AreEqual(3, all.TotalCount);
        CollectionAssert.AreEqual(
            new[] { "FREIGHT_MAX_UPLOAD", "FREIGHT_PAGE_SIZE", "SYSTEM_AUTO_AUDIT" },
            all.Items.Select(x => x.ConfigKey).ToArray());

        var freightGroup = await service.GetListAsync(
            adminId,
            new SystemConfigurationQueryRequest { ConfigGroup = "FREIGHT" });

        Assert.AreEqual(2, freightGroup.TotalCount);

        var disabledOnly = await service.GetListAsync(
            adminId,
            new SystemConfigurationQueryRequest { IsEnabled = false });

        Assert.AreEqual(1, disabledOnly.TotalCount);
        Assert.AreEqual("SYSTEM_AUTO_AUDIT", disabledOnly.Items[0].ConfigKey);

        var keyword = await service.GetListAsync(
            adminId,
            new SystemConfigurationQueryRequest { Keyword = "PAGE" });

        Assert.AreEqual(1, keyword.TotalCount);
        Assert.AreEqual("FREIGHT_PAGE_SIZE", keyword.Items[0].ConfigKey);

        var paged = await service.GetListAsync(
            adminId,
            new SystemConfigurationQueryRequest { PageNumber = 2, PageSize = 2 });

        Assert.AreEqual(3, paged.TotalCount);
        Assert.AreEqual(1, paged.Items.Count);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetAsync(normalId, first.Id));
        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetListAsync(normalId, new SystemConfigurationQueryRequest()));
    }

    private static async Task<long> CreateAdminAsync(CityRelayDbContext dbContext)
    {
        var adminId = await FileTestHelper.CreateUserAsync(dbContext, "管理员");
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            adminId,
            PlatformRoleCodes.PlatformAdmin);
        return adminId;
    }

    private static ISystemConfigurationService CreateService(
        CityRelayDbContext dbContext,
        IRequestContext? requestContext = null)
    {
        var context = requestContext ?? new TestRequestContext(
            TraceId,
            FileTestHelper.ClientIp,
            FileTestHelper.UserAgent);

        return new SystemConfigurationService(
            dbContext,
            new AuditLogWriter(dbContext, context));
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
