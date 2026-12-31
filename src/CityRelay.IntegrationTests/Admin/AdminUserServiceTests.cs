using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Admin;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Admin;

/// <summary>
/// 平台后台用户账户状态管理服务集成测试。
/// 覆盖禁用/恢复正常、审计、权限拒绝、参数与状态校验、自禁用禁止、并发冲突与会话撤销。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class AdminUserServiceTests
{
    private static AdminUserService CreateService(CityRelayDbContext dbContext)
    {
        return new AdminUserService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext));
    }

    private static async Task<byte[]> GetUserRowVersionAsync(
        CityRelayDbContext dbContext,
        long userId)
    {
        return await dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => x.RowVersion)
            .SingleAsync();
    }

    private static async Task<long> CreateActiveSessionAsync(
        CityRelayDbContext dbContext,
        long userId)
    {
        var now = DateTime.UtcNow;
        var session = new UserSession
        {
            SessionNo = Guid.NewGuid().ToString("N"),
            UserId = userId,
            RefreshTokenHash = Guid.NewGuid().ToByteArray()
                .Concat(Guid.NewGuid().ToByteArray())
                .ToArray(),
            ExpiresAt = now.AddDays(7),
            CreatedAt = now
        };

        dbContext.UserSessions.Add(session);
        await dbContext.SaveChangesAsync();

        return session.Id;
    }

    private static async Task<long> CreateIdentityAsync(
        CityRelayDbContext dbContext,
        long userId)
    {
        var now = DateTime.UtcNow;
        var identity = new UserIdentity
        {
            UserId = userId,
            ProviderCode = "PHONE",
            ProviderAppScope = "CITYRELAY_WEB",
            IdentityValueCiphertext = Guid.NewGuid().ToByteArray(),
            IdentityValueHash = Guid.NewGuid().ToByteArray()
                .Concat(Guid.NewGuid().ToByteArray())
                .ToArray(),
            IsVerified = true,
            VerifiedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.UserIdentities.Add(identity);
        await dbContext.SaveChangesAsync();

        return identity.Id;
    }

    [TestMethod]
    public async Task ChangeUserStatus_AsAdmin_ShouldDisableAndRestore_WithAuditAndSessionRevoke()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var targetId = await RbacTestHelper.CreateUserAsync(dbContext, "被处置用户");
        var sessionId = await CreateActiveSessionAsync(dbContext, targetId);

        var before = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == targetId);

        var rowVersion = await GetUserRowVersionAsync(dbContext, targetId);

        await service.ChangeUserStatusAsync(
            adminId,
            targetId,
            UserStatus.Disabled,
            rowVersion);

        dbContext.ChangeTracker.Clear();

        var disabled = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == targetId);

        Assert.AreEqual(UserStatus.Disabled, disabled.UserStatus);
        Assert.IsTrue(disabled.UpdatedAt >= before.UpdatedAt);

        var revokedSession = await dbContext.UserSessions
            .AsNoTracking()
            .SingleAsync(x => x.Id == sessionId);
        Assert.IsNotNull(revokedSession.RevokedAt);

        // 同状态重复调用应幂等成功，不刷新更新时间和审计。
        await service.ChangeUserStatusAsync(
            adminId,
            targetId,
            UserStatus.Disabled,
            await GetUserRowVersionAsync(dbContext, targetId));

        dbContext.ChangeTracker.Clear();

        var stillDisabled = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == targetId);
        Assert.AreEqual(UserStatus.Disabled, stillDisabled.UserStatus);
        Assert.AreEqual(
            1,
            await dbContext.AuditLogs
                .AsNoTracking()
                .CountAsync(x => x.ActionCode == AuditLogCodes.Actions.UserStatusChange));

        await service.ChangeUserStatusAsync(
            adminId,
            targetId,
            UserStatus.Normal,
            await GetUserRowVersionAsync(dbContext, targetId));

        dbContext.ChangeTracker.Clear();

        var restored = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == targetId);

        Assert.AreEqual(UserStatus.Normal, restored.UserStatus);

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.UserStatusChange)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, audits.Count);
        StringAssert.Contains(audits[0].ActionSummary, "禁用");
        StringAssert.Contains(audits[1].ActionSummary, "为正常状态");

        foreach (var audit in audits)
        {
            Assert.AreEqual(AuditLogCodes.Modules.Rbac, audit.ModuleCode);
            Assert.AreEqual(AuditLogCodes.ResourceTypes.User, audit.ResourceType);
            Assert.AreEqual(disabled.UserNo, audit.ResourceId);
            Assert.AreEqual(adminId, audit.ActorUserId);
            Assert.AreEqual(AuditOperatorType.PlatformAdmin, audit.ActorType);
            Assert.AreEqual(AuditActionResult.Success, audit.ActionResult);
        }
    }

    [TestMethod]
    public async Task ChangeUserStatus_ShouldDenyWithoutRbacManage_AndWriteFailureAudit()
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
        var targetId = await RbacTestHelper.CreateUserAsync(dbContext, "目标用户");

        var rowVersion = await GetUserRowVersionAsync(dbContext, targetId);

        foreach (var operatorId in new[] { auditorId, normalId })
        {
            var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
                () => service.ChangeUserStatusAsync(
                    operatorId,
                    targetId,
                    UserStatus.Disabled,
                    rowVersion));

            Assert.AreEqual("无权变更用户账户状态。", exception.Message);
        }

        var unavailable = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeUserStatusAsync(
                disabledAdminId,
                targetId,
                UserStatus.Disabled,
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
            Assert.AreEqual(AuditLogCodes.Modules.Rbac, failure.ModuleCode);
            Assert.AreEqual(AuditLogCodes.ResourceTypes.User, failure.ResourceType);
            Assert.AreEqual(targetId.ToString(), failure.ResourceId);
            Assert.AreEqual(AuditOperatorType.NormalUser, failure.ActorType);
            Assert.AreEqual(AuditActionResult.Failure, failure.ActionResult);
        }

        Assert.AreEqual(auditorId, failures[0].ActorUserId);
        Assert.AreEqual(normalId, failures[1].ActorUserId);

        // 被拒绝后目标用户状态保持不变。
        var target = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == targetId);
        Assert.AreEqual(UserStatus.Normal, target.UserStatus);
    }

    [TestMethod]
    public async Task ChangeUserStatus_ShouldRejectCancelledTargetAndSelfDisable()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var cancelledId = await RbacTestHelper.CreateUserAsync(
            dbContext,
            "已注销用户",
            UserStatus.Cancelled);

        var cancelledRv = await GetUserRowVersionAsync(dbContext, cancelledId);

        var cancelledException = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeUserStatusAsync(
                adminId,
                cancelledId,
                UserStatus.Disabled,
                cancelledRv));

        Assert.AreEqual("已注销用户不能变更状态。", cancelledException.Message);

        var adminRv = await GetUserRowVersionAsync(dbContext, adminId);

        var selfException = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeUserStatusAsync(
                adminId,
                adminId,
                UserStatus.Disabled,
                adminRv));

        Assert.AreEqual("不能禁用当前登录的账户。", selfException.Message);

        var selfCancelException = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeUserStatusAsync(
                adminId,
                adminId,
                UserStatus.Cancelled,
                adminRv));

        Assert.AreEqual("不能注销当前登录的账户。", selfCancelException.Message);

        var missingException = await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => service.ChangeUserStatusAsync(
                adminId,
                99999901,
                UserStatus.Disabled,
                adminRv));

        Assert.AreEqual("用户不存在。", missingException.Message);

        // 处置失败不产生成功审计，也不改变状态。
        var admin = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == adminId);
        Assert.AreEqual(UserStatus.Normal, admin.UserStatus);
        Assert.AreEqual(
            0,
            await dbContext.AuditLogs
                .AsNoTracking()
                .CountAsync(x => x.ActionCode == AuditLogCodes.Actions.UserStatusChange));
    }

    [TestMethod]
    public async Task ChangeUserStatus_ShouldValidateParameters()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var targetId = await RbacTestHelper.CreateUserAsync(dbContext, "目标用户");
        var rowVersion = await GetUserRowVersionAsync(dbContext, targetId);

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.ChangeUserStatusAsync(
                adminId,
                targetId,
                UserStatus.Disabled,
                Array.Empty<byte>()));

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.ChangeUserStatusAsync(
                adminId,
                targetId,
                (UserStatus)99,
                rowVersion));

        var target = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == targetId);
        Assert.AreEqual(UserStatus.Normal, target.UserStatus);
    }

    [TestMethod]
    public async Task ChangeUserStatus_WithStaleRowVersion_ShouldThrowConcurrencyException()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var targetId = await RbacTestHelper.CreateUserAsync(dbContext, "目标用户");
        var originalRv = await GetUserRowVersionAsync(dbContext, targetId);

        await service.ChangeUserStatusAsync(
            adminId,
            targetId,
            UserStatus.Disabled,
            originalRv);

        dbContext.ChangeTracker.Clear();

        // 复用旧并发令牌恢复状态应触发并发冲突，由控制器映射为 409。
        await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(
            () => service.ChangeUserStatusAsync(
                adminId,
                targetId,
                UserStatus.Normal,
                originalRv));

        dbContext.ChangeTracker.Clear();

        var target = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == targetId);
        Assert.AreEqual(UserStatus.Disabled, target.UserStatus);
    }

    [TestMethod]
    public async Task ChangeUserStatus_ToCancelled_ShouldDeactivate_WithSessionRevokeAuditAndIdentityRetained()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var targetId = await RbacTestHelper.CreateUserAsync(dbContext, "待注销用户");
        var sessionId = await CreateActiveSessionAsync(dbContext, targetId);
        var identityId = await CreateIdentityAsync(dbContext, targetId);

        var before = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == targetId);

        await service.ChangeUserStatusAsync(
            adminId,
            targetId,
            UserStatus.Cancelled,
            await GetUserRowVersionAsync(dbContext, targetId));

        dbContext.ChangeTracker.Clear();

        var cancelled = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == targetId);

        Assert.AreEqual(UserStatus.Cancelled, cancelled.UserStatus);
        Assert.IsTrue(cancelled.UpdatedAt > before.UpdatedAt);

        // 注销后全部未撤销会话被撤销。
        var revokedSession = await dbContext.UserSessions
            .AsNoTracking()
            .SingleAsync(x => x.Id == sessionId);
        Assert.IsNotNull(revokedSession.RevokedAt);

        // 登录身份绑定必须保留，避免同一身份被再次注册为新账户。
        var identity = await dbContext.UserIdentities
            .AsNoTracking()
            .SingleAsync(x => x.Id == identityId);
        Assert.AreEqual(targetId, identity.UserId);

        // 已注销账户不可再恢复或重复注销。
        var repeatException = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeUserStatusAsync(
                adminId,
                targetId,
                UserStatus.Normal,
                cancelled.RowVersion));
        Assert.AreEqual("已注销用户不能变更状态。", repeatException.Message);

        dbContext.ChangeTracker.Clear();

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.UserStatusChange)
            .ToListAsync();

        Assert.AreEqual(1, audits.Count);
        var audit = audits[0];
        StringAssert.Contains(audit.ActionSummary, "注销");
        Assert.AreEqual(AuditLogCodes.Modules.Rbac, audit.ModuleCode);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.User, audit.ResourceType);
        Assert.AreEqual(cancelled.UserNo, audit.ResourceId);
        Assert.AreEqual(adminId, audit.ActorUserId);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, audit.ActorType);
        Assert.AreEqual(AuditActionResult.Success, audit.ActionResult);
    }

    [TestMethod]
    public async Task ChangeUserStatus_ToCancelled_FromDisabled_ShouldAlsoBeAllowed()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var targetId = await RbacTestHelper.CreateUserAsync(dbContext, "禁用待注销用户");

        await service.ChangeUserStatusAsync(
            adminId,
            targetId,
            UserStatus.Disabled,
            await GetUserRowVersionAsync(dbContext, targetId));

        dbContext.ChangeTracker.Clear();

        var sessionId = await CreateActiveSessionAsync(dbContext, targetId);

        await service.ChangeUserStatusAsync(
            adminId,
            targetId,
            UserStatus.Cancelled,
            await GetUserRowVersionAsync(dbContext, targetId));

        dbContext.ChangeTracker.Clear();

        var cancelled = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == targetId);
        Assert.AreEqual(UserStatus.Cancelled, cancelled.UserStatus);

        var session = await dbContext.UserSessions
            .AsNoTracking()
            .SingleAsync(x => x.Id == sessionId);
        Assert.IsNotNull(session.RevokedAt);

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.UserStatusChange)
            .OrderBy(x => x.Id)
            .ToListAsync();
        Assert.AreEqual(2, audits.Count);
        StringAssert.Contains(audits[0].ActionSummary, "禁用");
        StringAssert.Contains(audits[1].ActionSummary, "注销");
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
