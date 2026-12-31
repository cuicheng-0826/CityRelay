using CityRelay.Application.Audits;
using CityRelay.Application.Audits.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Files;

/// <summary>
/// 审计日志写入与查询集成测试（DB13）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class AuditLogServiceTests
{
    [TestMethod]
    public async Task Query_ShouldReturnFilteredAndPagedResult_ForAdminAndAuditor()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await FileTestHelper.CreateUserAsync(dbContext, "管理员");
        var auditorId = await FileTestHelper.CreateUserAsync(dbContext, "审核员");
        var normalId = await FileTestHelper.CreateUserAsync(dbContext, "普通用户");
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            adminId,
            PlatformRoleCodes.PlatformAdmin);
        await FileTestHelper.AssignRoleAsync(
            dbContext,
            auditorId,
            PlatformRoleCodes.PlatformAuditor);

        var baseTime = DateTime.UtcNow.AddHours(-1);

        dbContext.AuditLogs.AddRange(
            new AuditLog
            {
                TraceId = "trace-a",
                ActorUserId = adminId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.File,
                ActionCode = AuditLogCodes.Actions.FileUpload,
                ResourceType = AuditLogCodes.ResourceTypes.File,
                ResourceId = "F1",
                ActionResult = AuditActionResult.Success,
                ClientIp = "10.0.0.1",
                ActionSummary = "上传文件 F1。",
                CreatedAt = baseTime.AddMinutes(10)
            },
            new AuditLog
            {
                TraceId = "trace-b",
                ActorUserId = normalId,
                ActorType = AuditOperatorType.NormalUser,
                ModuleCode = AuditLogCodes.Modules.Deal,
                ActionCode = AuditLogCodes.Actions.DealCreate,
                ResourceType = AuditLogCodes.ResourceTypes.Deal,
                ResourceId = "D1",
                ActionResult = AuditActionResult.Failure,
                ClientIp = "10.0.0.2",
                ActionSummary = "创建成交失败。",
                CreatedAt = baseTime.AddMinutes(20)
            },
            new AuditLog
            {
                TraceId = "trace-a",
                ActorUserId = null,
                ActorType = AuditOperatorType.System,
                ModuleCode = AuditLogCodes.Modules.SystemConfig,
                ActionCode = AuditLogCodes.Actions.ConfigUpdate,
                ResourceType = AuditLogCodes.ResourceTypes.SystemConfig,
                ResourceId = "K1",
                ActionResult = AuditActionResult.Success,
                ActionSummary = "系统更新配置。",
                CreatedAt = baseTime.AddMinutes(30)
            });

        await dbContext.SaveChangesAsync();

        var service = CreateService(dbContext);

        var all = await service.QueryAsync(adminId, new AuditLogQueryRequest());

        Assert.AreEqual(3, all.TotalCount);
        Assert.AreEqual(3, all.Items.Count);
        Assert.AreEqual("trace-a", all.Items[0].TraceId);
        Assert.AreEqual("K1", all.Items[0].ResourceId);
        Assert.AreEqual("D1", all.Items[1].ResourceId);
        Assert.AreEqual("F1", all.Items[2].ResourceId);
        Assert.IsNull(all.Items[0].ActorUserId);
        Assert.AreEqual(AuditOperatorType.System, all.Items[0].ActorType);

        var auditorAll = await service.QueryAsync(auditorId, new AuditLogQueryRequest());
        Assert.AreEqual(3, auditorAll.TotalCount);

        Assert.AreEqual(
            2,
            (await service.QueryAsync(adminId, new AuditLogQueryRequest { TraceId = "trace-a" })).TotalCount);

        Assert.AreEqual(
            1,
            (await service.QueryAsync(adminId, new AuditLogQueryRequest { ModuleCode = AuditLogCodes.Modules.Deal })).TotalCount);

        Assert.AreEqual(
            1,
            (await service.QueryAsync(adminId, new AuditLogQueryRequest
            {
                ResourceType = AuditLogCodes.ResourceTypes.File,
                ResourceId = "F1"
            })).TotalCount);

        Assert.AreEqual(
            1,
            (await service.QueryAsync(adminId, new AuditLogQueryRequest
            {
                ActionResult = AuditActionResult.Failure
            })).TotalCount);

        Assert.AreEqual(
            1,
            (await service.QueryAsync(adminId, new AuditLogQueryRequest { ActorUserId = normalId })).TotalCount);

        Assert.AreEqual(
            1,
            (await service.QueryAsync(adminId, new AuditLogQueryRequest { ActorType = AuditOperatorType.System })).TotalCount);

        Assert.AreEqual(
            1,
            (await service.QueryAsync(adminId, new AuditLogQueryRequest
            {
                ActionCode = AuditLogCodes.Actions.ConfigUpdate
            })).TotalCount);

        Assert.AreEqual(
            2,
            (await service.QueryAsync(adminId, new AuditLogQueryRequest
            {
                CreatedFrom = baseTime.AddMinutes(5),
                CreatedTo = baseTime.AddMinutes(25)
            })).TotalCount);

        var paged = await service.QueryAsync(
            adminId,
            new AuditLogQueryRequest { PageNumber = 2, PageSize = 1 });

        Assert.AreEqual(3, paged.TotalCount);
        Assert.AreEqual(1, paged.Items.Count);
        Assert.AreEqual("D1", paged.Items[0].ResourceId);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.QueryAsync(normalId, new AuditLogQueryRequest()));

        var deniedAudit = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x => x.ModuleCode == AuditLogCodes.Modules.AuditLog);

        Assert.AreEqual(AuditOperatorType.NormalUser, deniedAudit.ActorType);
        Assert.AreEqual(normalId, deniedAudit.ActorUserId);
        Assert.AreEqual(AuditActionResult.Failure, deniedAudit.ActionResult);
        Assert.AreEqual(AuditLogCodes.Actions.AuditLogQuery, deniedAudit.ActionCode);
    }

    [TestMethod]
    public async Task Query_ShouldValidateRequestParameters()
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

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.QueryAsync(adminId, new AuditLogQueryRequest { PageNumber = 0 }));
        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.QueryAsync(adminId, new AuditLogQueryRequest { PageSize = 101 }));
        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.QueryAsync(adminId, new AuditLogQueryRequest { ActorType = (AuditOperatorType)9 }));
        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.QueryAsync(adminId, new AuditLogQueryRequest { ActionResult = (AuditActionResult)9 }));
        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.QueryAsync(adminId, new AuditLogQueryRequest
            {
                CreatedFrom = DateTime.UtcNow,
                CreatedTo = DateTime.UtcNow.AddMinutes(-1)
            }));
    }

    [TestMethod]
    public async Task Writer_ShouldFillRequestContextAndSanitizeSummary()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await FileTestHelper.CreateUserAsync(dbContext, "管理员");

        var context = new TestRequestContext(
            traceId: "trace-writer",
            clientIp: "192.168.1.5",
            userAgent: "UA-Test");

        var writer = new AuditLogWriter(dbContext, context);

        await writer.WriteAsync(
            new AuditLogEntry
            {
                ActorUserId = adminId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.SystemConfig,
                ActionCode = AuditLogCodes.Actions.ConfigUpdate,
                ResourceType = AuditLogCodes.ResourceTypes.SystemConfig,
                ResourceId = "FREIGHT_PAGE_SIZE",
                ActionResult = AuditActionResult.Failure,
                ActionSummary = "敏感输入 password=secret123 token=abc456"
            });

        dbContext.ChangeTracker.Clear();

        var audit = await dbContext.AuditLogs.AsNoTracking().SingleAsync();

        Assert.AreEqual("trace-writer", audit.TraceId);
        Assert.AreEqual("192.168.1.5", audit.ClientIp);
        Assert.AreEqual("UA-Test", audit.UserAgent);
        Assert.AreEqual(adminId, audit.ActorUserId);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, audit.ActorType);
        Assert.AreEqual(AuditActionResult.Failure, audit.ActionResult);
        Assert.AreEqual("FREIGHT_PAGE_SIZE", audit.ResourceId);
        Assert.IsNotNull(audit.ActionSummary);
        Assert.IsFalse(audit.ActionSummary.Contains("secret123"));
        Assert.IsFalse(audit.ActionSummary.Contains("abc456"));
        Assert.IsTrue(audit.ActionSummary.Contains("password=***"));
        Assert.IsTrue(audit.CreatedAt > DateTime.UtcNow.AddMinutes(-5));
    }

    [TestMethod]
    public async Task Writer_ShouldGenerateTraceIdWhenMissing_AndRejectInvalidActor()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var userId = await FileTestHelper.CreateUserAsync(dbContext);

        var writer = new AuditLogWriter(
            dbContext,
            new TestRequestContext(traceId: null, clientIp: null, userAgent: null));

        await writer.WriteAsync(
            new AuditLogEntry
            {
                ActorUserId = null,
                ActorType = AuditOperatorType.System,
                ModuleCode = AuditLogCodes.Modules.SystemConfig,
                ActionCode = AuditLogCodes.Actions.ConfigUpdate,
                ActionResult = AuditActionResult.Success,
                ActionSummary = "系统任务。"
            });

        dbContext.ChangeTracker.Clear();

        var audit = await dbContext.AuditLogs.AsNoTracking().SingleAsync();
        Assert.AreEqual(32, audit.TraceId.Length);
        Assert.IsNull(audit.ActorUserId);
        Assert.AreEqual(AuditOperatorType.System, audit.ActorType);
        Assert.IsNull(audit.ClientIp);
        Assert.IsNull(audit.UserAgent);

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => writer.WriteAsync(
                new AuditLogEntry
                {
                    ActorUserId = userId,
                    ActorType = AuditOperatorType.System,
                    ModuleCode = AuditLogCodes.Modules.SystemConfig,
                    ActionCode = AuditLogCodes.Actions.ConfigUpdate
                }));

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => writer.WriteAsync(
                new AuditLogEntry
                {
                    ActorUserId = null,
                    ActorType = AuditOperatorType.NormalUser,
                    ModuleCode = AuditLogCodes.Modules.SystemConfig,
                    ActionCode = AuditLogCodes.Actions.ConfigUpdate
                }));

        Assert.AreEqual(1, await dbContext.AuditLogs.CountAsync());
    }

    private static IAuditLogService CreateService(CityRelayDbContext dbContext)
    {
        return new AuditLogService(
            dbContext,
            new AuditLogWriter(
                dbContext,
                new TestRequestContext(
                    "trace-query-test",
                    FileTestHelper.ClientIp,
                    FileTestHelper.UserAgent)));
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
