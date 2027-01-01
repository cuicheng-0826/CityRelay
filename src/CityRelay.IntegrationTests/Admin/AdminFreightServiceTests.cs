using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Admin;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Admin;

/// <summary>
/// 平台后台货源状态变更服务集成测试。
/// 覆盖平台管理员上架/恢复上架/下架、上架历史与审计、权限拒绝（角色 + 权限双重条件）、
/// 状态校验、过期与指定司机校验、参数校验、幂等与并发冲突。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class AdminFreightServiceTests
{
    private static AdminFreightService CreateService(CityRelayDbContext dbContext)
    {
        return new AdminFreightService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext));
    }

    private static async Task<byte[]> GetRowVersionAsync(
        CityRelayDbContext dbContext,
        long freightId)
    {
        return await FreightTestHelper.GetRowVersionAsync(dbContext, freightId);
    }

    [TestMethod]
    public async Task ChangeStatus_AsAdmin_ShouldPublishResumeAndOffline_WithHistoryAndAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext, "货主甲");
        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            FreightStatus.Draft,
            FreightAuditStatus.NotSubmitted);

        await service.ChangeStatusAsync(
            adminId,
            freightId,
            FreightStatus.Recruiting,
            await GetRowVersionAsync(dbContext, freightId));

        dbContext.ChangeTracker.Clear();

        var published = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == freightId);

        Assert.AreEqual(FreightStatus.Recruiting, published.FreightStatus);
        Assert.AreEqual(FreightAuditStatus.Approved, published.AuditStatus);
        Assert.IsNotNull(published.PublishedAt);

        var publishedAt = published.PublishedAt;

        var historyRecords = await dbContext.FreightAuditRecords
            .AsNoTracking()
            .Where(x => x.FreightId == freightId)
            .ToListAsync();

        Assert.AreEqual(1, historyRecords.Count);
        var history = historyRecords[0];
        Assert.AreEqual(freightId, history.FreightId);
        Assert.AreEqual(1, history.FreightVersion);
        Assert.AreEqual(AuditActionType.Approved, history.AuditAction);
        Assert.AreEqual(FreightAuditStatus.NotSubmitted, history.PreviousAuditStatus);
        Assert.AreEqual(FreightAuditStatus.Approved, history.CurrentAuditStatus);
        Assert.AreEqual("后台管理员上架。", history.AuditRemark);
        Assert.AreEqual(adminId, history.OperatorUserId);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, history.OperatorType);

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.FreightStatusChange)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(1, audits.Count);
        Assert.AreEqual(AuditLogCodes.Modules.Freight, audits[0].ModuleCode);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.Freight, audits[0].ResourceType);
        Assert.AreEqual(published.FreightNo, audits[0].ResourceId);
        Assert.AreEqual(adminId, audits[0].ActorUserId);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, audits[0].ActorType);
        Assert.AreEqual(AuditActionResult.Success, audits[0].ActionResult);
        StringAssert.Contains(audits[0].ActionSummary, "后台管理员上架货源");
        StringAssert.Contains(audits[0].ActionSummary, published.FreightNo);

        // 同状态重复调用应幂等成功，不新增历史与审计。
        await service.ChangeStatusAsync(
            adminId,
            freightId,
            FreightStatus.Recruiting,
            await GetRowVersionAsync(dbContext, freightId));

        dbContext.ChangeTracker.Clear();

        Assert.AreEqual(
            1,
            await dbContext.FreightAuditRecords
                .AsNoTracking()
                .CountAsync(x => x.FreightId == freightId));
        Assert.AreEqual(
            1,
            await dbContext.AuditLogs
                .AsNoTracking()
                .CountAsync(x => x.ActionCode == AuditLogCodes.Actions.FreightStatusChange));

        // 下架不新增上架历史，写成功审计。
        await service.ChangeStatusAsync(
            adminId,
            freightId,
            FreightStatus.Offline,
            await GetRowVersionAsync(dbContext, freightId));

        dbContext.ChangeTracker.Clear();

        var offlined = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == freightId);
        Assert.AreEqual(FreightStatus.Offline, offlined.FreightStatus);
        Assert.AreEqual(publishedAt, offlined.PublishedAt);

        // 下架后重新上架保留首次发布时间，并新增上架历史。
        await service.ChangeStatusAsync(
            adminId,
            freightId,
            FreightStatus.Recruiting,
            await GetRowVersionAsync(dbContext, freightId));

        dbContext.ChangeTracker.Clear();

        var republished = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == freightId);
        Assert.AreEqual(FreightStatus.Recruiting, republished.FreightStatus);
        Assert.AreEqual(publishedAt, republished.PublishedAt);
        Assert.AreEqual(
            2,
            await dbContext.FreightAuditRecords
                .AsNoTracking()
                .CountAsync(x => x.FreightId == freightId));

        var allAudits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.FreightStatusChange)
            .OrderBy(x => x.Id)
            .ToListAsync();
        Assert.AreEqual(3, allAudits.Count);
        StringAssert.Contains(allAudits[1].ActionSummary, "后台管理员下架货源");

        // 暂停后恢复不改变发布时间、不新增上架历史，审计摘要为恢复上架。
        var pausedAt = new DateTime(2027, 1, 1, 6, 0, 0, DateTimeKind.Utc);
        var pausedId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            FreightStatus.Paused,
            FreightAuditStatus.Approved,
            publishedAt: pausedAt);

        await service.ChangeStatusAsync(
            adminId,
            pausedId,
            FreightStatus.Recruiting,
            await GetRowVersionAsync(dbContext, pausedId));

        dbContext.ChangeTracker.Clear();

        var resumed = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == pausedId);
        Assert.AreEqual(FreightStatus.Recruiting, resumed.FreightStatus);
        Assert.AreEqual(FreightAuditStatus.Approved, resumed.AuditStatus);
        Assert.AreEqual(pausedAt, resumed.PublishedAt);
        Assert.AreEqual(
            0,
            await dbContext.FreightAuditRecords
                .AsNoTracking()
                .CountAsync(x => x.FreightId == pausedId));

        var resumeAudit = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.FreightStatusChange)
            .OrderByDescending(x => x.Id)
            .FirstAsync();
        StringAssert.Contains(resumeAudit.ActionSummary, "恢复上架货源");
    }

    [TestMethod]
    public async Task ChangeStatus_ShouldDenyAuditorAndNormalUser_AndWriteFailureAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        await RbacTestHelper.SeedAsync(dbContext);
        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext, "平台审核员");
        var normalId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");
        var disabledAdminId = await RbacTestHelper.CreateAdminAsync(
            dbContext,
            "禁用管理员",
            UserStatus.Disabled);
        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext, "货主甲");
        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            FreightStatus.Draft,
            FreightAuditStatus.NotSubmitted);
        var freight = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == freightId);

        var rowVersion = await GetRowVersionAsync(dbContext, freightId);

        // 平台审核员持有 FREIGHT_AUDIT 但不具备 PLATFORM_ADMIN 角色，仍应被拒绝。
        foreach (var operatorId in new[] { auditorId, normalId })
        {
            var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
                () => service.ChangeStatusAsync(
                    operatorId,
                    freight.Id,
                    FreightStatus.Recruiting,
                    rowVersion));

            Assert.AreEqual("无权变更货源状态。", exception.Message);
        }

        var unavailable = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeStatusAsync(
                disabledAdminId,
                freight.Id,
                FreightStatus.Recruiting,
                rowVersion));

        Assert.AreEqual("操作人账户不可用。", unavailable.Message);

        var failures = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.AccessDenied)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, failures.Count);

        foreach (var failure in failures)
        {
            Assert.AreEqual(AuditLogCodes.Modules.Freight, failure.ModuleCode);
            Assert.AreEqual(AuditLogCodes.ResourceTypes.Freight, failure.ResourceType);
            Assert.AreEqual(freight.Id.ToString(), failure.ResourceId);
            Assert.AreEqual(AuditOperatorType.NormalUser, failure.ActorType);
            Assert.AreEqual(AuditActionResult.Failure, failure.ActionResult);
            StringAssert.Contains(failure.ActionSummary, "无权变更货源状态");
        }

        Assert.AreEqual(auditorId, failures[0].ActorUserId);
        Assert.AreEqual(normalId, failures[1].ActorUserId);

        dbContext.ChangeTracker.Clear();

        var unchanged = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == freight.Id);
        Assert.AreEqual(FreightStatus.Draft, unchanged.FreightStatus);
        Assert.AreEqual(
            0,
            await dbContext.AuditLogs
                .AsNoTracking()
                .CountAsync(x => x.ActionCode == AuditLogCodes.Actions.FreightStatusChange));
    }

    [TestMethod]
    public async Task ChangeStatus_ShouldRejectInvalidStatesExpiredMissingTargetAndMissingFreight()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext, "货主甲");

        var expiredId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            FreightStatus.Expired,
            FreightAuditStatus.Approved);
        var expiredRv = await GetRowVersionAsync(dbContext, expiredId);

        var upExpired = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeStatusAsync(
                adminId, expiredId, FreightStatus.Recruiting, expiredRv));
        Assert.AreEqual("当前货源状态不允许上架或恢复。", upExpired.Message);

        var downExpired = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeStatusAsync(
                adminId, expiredId, FreightStatus.Offline, expiredRv));
        Assert.AreEqual("当前货源状态不允许下架。", downExpired.Message);

        var dealedId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            FreightStatus.Dealed,
            FreightAuditStatus.Approved);
        var dealedRv = await GetRowVersionAsync(dbContext, dealedId);

        var upDealed = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeStatusAsync(
                adminId, dealedId, FreightStatus.Recruiting, dealedRv));
        Assert.AreEqual("当前货源状态不允许上架或恢复。", upDealed.Message);

        var downDealed = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeStatusAsync(
                adminId, dealedId, FreightStatus.Offline, dealedRv));
        Assert.AreEqual("当前货源状态不允许下架。", downDealed.Message);

        // 下架状态但有效期已过：上架拒绝。
        var offlineExpiredId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            FreightStatus.Offline,
            FreightAuditStatus.Approved,
            expiresAt: DateTime.UtcNow.AddDays(-1));

        var offlineExpiredRv = await GetRowVersionAsync(dbContext, offlineExpiredId);
        var expiredPublish = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeStatusAsync(
                adminId,
                offlineExpiredId,
                FreightStatus.Recruiting,
                offlineExpiredRv));
        Assert.AreEqual("货源已过期，不能上架。", expiredPublish.Message);

        // 指定司机可见但未指定任何司机：上架拒绝。
        var assignedId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            FreightStatus.Draft,
            FreightAuditStatus.NotSubmitted,
            FreightVisibilityType.AssignedDriversOnly);

        var assignedRv = await GetRowVersionAsync(dbContext, assignedId);
        var missingTarget = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeStatusAsync(
                adminId,
                assignedId,
                FreightStatus.Recruiting,
                assignedRv));
        Assert.AreEqual("指定司机可见的货源必须至少指定一位司机。", missingTarget.Message);

        var missing = await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => service.ChangeStatusAsync(
                adminId,
                99999999L,
                FreightStatus.Recruiting,
                expiredRv));
        Assert.AreEqual("货源不存在。", missing.Message);

        // 所有失败均不产生成功审计。
        Assert.AreEqual(
            0,
            await dbContext.AuditLogs
                .AsNoTracking()
                .CountAsync(x => x.ActionCode == AuditLogCodes.Actions.FreightStatusChange));
    }

    [TestMethod]
    public async Task ChangeStatus_ShouldValidateParametersAndConcurrency()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext, "货主甲");
        var freightId = await FreightTestHelper.CreateFreightAsync(
            dbContext,
            publisherId,
            FreightStatus.Draft,
            FreightAuditStatus.NotSubmitted);
        var rowVersion = await GetRowVersionAsync(dbContext, freightId);

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.ChangeStatusAsync(
                adminId,
                freightId,
                FreightStatus.Recruiting,
                Array.Empty<byte>()));

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.ChangeStatusAsync(
                adminId,
                freightId,
                (FreightStatus)99,
                rowVersion));

        var unsupported = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeStatusAsync(
                adminId,
                freightId,
                FreightStatus.Paused,
                rowVersion));
        Assert.AreEqual("后台仅支持上架与下架操作。", unsupported.Message);

        await service.ChangeStatusAsync(
            adminId,
            freightId,
            FreightStatus.Recruiting,
            rowVersion);

        dbContext.ChangeTracker.Clear();

        // 复用旧并发令牌再次变更应触发并发冲突，由控制器映射为 409。
        await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(
            () => service.ChangeStatusAsync(
                adminId,
                freightId,
                FreightStatus.Offline,
                rowVersion));

        dbContext.ChangeTracker.Clear();

        var freight = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == freightId);
        Assert.AreEqual(FreightStatus.Recruiting, freight.FreightStatus);
        Assert.AreEqual(
            1,
            await dbContext.AuditLogs
                .AsNoTracking()
                .CountAsync(x => x.ActionCode == AuditLogCodes.Actions.FreightStatusChange));
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
