using CityRelay.Application.Rbac.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Rbac;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Rbac;

/// <summary>
/// 后台角色与权限管理服务集成测试（RBAC）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class RbacServiceTests
{
    private static RbacService CreateService(CityRelayDbContext dbContext)
    {
        return new RbacService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext));
    }

    private static async Task<long> GetRoleIdAsync(
        CityRelayDbContext dbContext,
        string roleCode)
    {
        return await dbContext.Roles
            .AsNoTracking()
            .Where(x => x.RoleCode == roleCode)
            .Select(x => x.Id)
            .SingleAsync();
    }

    private static async Task<long> GetPermissionIdAsync(
        CityRelayDbContext dbContext,
        string permissionCode)
    {
        return await dbContext.Permissions
            .AsNoTracking()
            .Where(x => x.PermissionCode == permissionCode)
            .Select(x => x.Id)
            .SingleAsync();
    }

    [TestMethod]
    public async Task CreateRole_ShouldPersistAndWriteAudit_AndRejectDuplicate()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var service = CreateService(dbContext);

        var created = await service.CreateRoleAsync(
            adminId,
            new CreateRoleRequest
            {
                RoleCode = " OPS_VIEWER ",
                RoleName = " 运营查看员 ",
                Description = " 仅可查看运营数据的自定义角色 "
            });

        Assert.IsTrue(created.Id > 0);
        Assert.AreEqual("OPS_VIEWER", created.RoleCode);
        Assert.AreEqual("运营查看员", created.RoleName);
        Assert.AreEqual("仅可查看运营数据的自定义角色", created.Description);
        Assert.IsFalse(created.IsSystem);
        Assert.AreEqual(BackendRoleStatus.Enabled, created.IsEnabled);
        Assert.IsTrue(created.RowVersion.Length > 0);

        dbContext.ChangeTracker.Clear();

        var entity = await dbContext.Roles
            .AsNoTracking()
            .SingleAsync(x => x.Id == created.Id);

        Assert.AreEqual("OPS_VIEWER", entity.RoleCode);
        Assert.AreEqual("运营查看员", entity.RoleName);
        Assert.IsFalse(entity.IsSystem);
        Assert.AreEqual(BackendRoleStatus.Enabled, entity.IsEnabled);
        Assert.IsTrue(entity.CreatedAt > DateTime.UtcNow.AddMinutes(-5));

        var successAudit = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Success)
            .SingleAsync();

        Assert.AreEqual(AuditLogCodes.Modules.Rbac, successAudit.ModuleCode);
        Assert.AreEqual(AuditLogCodes.Actions.RoleCreate, successAudit.ActionCode);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.Role, successAudit.ResourceType);
        Assert.AreEqual("OPS_VIEWER", successAudit.ResourceId);
        Assert.AreEqual(AuditOperatorType.PlatformAdmin, successAudit.ActorType);
        Assert.AreEqual(adminId, successAudit.ActorUserId);

        // 重复角色编码被拒绝并写入失败审计。
        var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateRoleAsync(
                adminId,
                new CreateRoleRequest
                {
                    RoleCode = "OPS_VIEWER",
                    RoleName = "重复角色"
                }));

        Assert.AreEqual("角色编码已存在。", exception.Message);

        dbContext.ChangeTracker.Clear();

        // 2 个默认种子角色 + 本次创建的 1 个自定义角色；重复请求未落库。
        Assert.AreEqual(3, await dbContext.Roles.CountAsync());

        var failureAudit = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Failure)
            .SingleAsync();

        Assert.AreEqual(AuditLogCodes.Actions.RoleCreate, failureAudit.ActionCode);
        Assert.AreEqual("OPS_VIEWER", failureAudit.ResourceId);
        Assert.AreEqual(adminId, failureAudit.ActorUserId);
    }

    [TestMethod]
    public async Task UpdateRole_ShouldUpdateAndGuardRowVersionConcurrency()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var service = CreateService(dbContext);

        var created = await service.CreateRoleAsync(
            adminId,
            new CreateRoleRequest
            {
                RoleCode = "OPS_SUPPORT",
                RoleName = "运营支持"
            });

        dbContext.ChangeTracker.Clear();

        // 用独立上下文抬高 RowVersion，制造并发修改。
        await using (var otherContext = testDb.CreateDbContext())
        {
            var otherRole = await otherContext.Roles
                .SingleAsync(x => x.Id == created.Id);

            otherRole.RoleName = "并发修改名称";
            otherRole.UpdatedAt = DateTime.UtcNow;

            await otherContext.SaveChangesAsync();
        }

        var concurrencyException =
            await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(
                () => service.UpdateRoleAsync(
                    adminId,
                    created.Id,
                    new UpdateRoleRequest
                    {
                        RoleName = "新名称",
                        Description = "新说明",
                        RowVersion = created.RowVersion
                    }));

        StringAssert.Contains(concurrencyException.Message, "刷新后重试");

        dbContext.ChangeTracker.Clear();

        var persisted = await dbContext.Roles
            .AsNoTracking()
            .SingleAsync(x => x.Id == created.Id);

        Assert.AreEqual("并发修改名称", persisted.RoleName);

        // 并发失败不得写入成功审计。
        Assert.AreEqual(
            0,
            await dbContext.AuditLogs
                .AsNoTracking()
                .CountAsync(x => x.ActionCode == AuditLogCodes.Actions.RoleUpdate));

        var updated = await service.UpdateRoleAsync(
            adminId,
            created.Id,
            new UpdateRoleRequest
            {
                RoleName = "运营支持专员",
                Description = "处理运营支持工单",
                RowVersion = persisted.RowVersion
            });

        Assert.AreEqual("运营支持专员", updated.RoleName);
        Assert.AreEqual("处理运营支持工单", updated.Description);
        Assert.AreNotEqual(
            Convert.ToBase64String(persisted.RowVersion),
            Convert.ToBase64String(updated.RowVersion));

        dbContext.ChangeTracker.Clear();

        var reloaded = await dbContext.Roles
            .AsNoTracking()
            .SingleAsync(x => x.Id == created.Id);

        Assert.AreEqual("运营支持专员", reloaded.RoleName);
        Assert.AreEqual("处理运营支持工单", reloaded.Description);

        var audit = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x => x.ActionCode == AuditLogCodes.Actions.RoleUpdate);

        Assert.AreEqual(AuditLogCodes.ResourceTypes.Role, audit.ResourceType);
        Assert.AreEqual("OPS_SUPPORT", audit.ResourceId);
        Assert.AreEqual(AuditActionResult.Success, audit.ActionResult);
        Assert.AreEqual(adminId, audit.ActorUserId);
    }

    [TestMethod]
    public async Task UpdateRoleStatus_ShouldToggleStatusAndWriteAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var service = CreateService(dbContext);

        var created = await service.CreateRoleAsync(
            adminId,
            new CreateRoleRequest
            {
                RoleCode = "OPS_TEMP",
                RoleName = "临时运营角色"
            });

        var disabled = await service.UpdateRoleStatusAsync(
            adminId,
            created.Id,
            new UpdateRoleStatusRequest
            {
                Status = BackendRoleStatus.Disabled,
                RowVersion = created.RowVersion
            });

        Assert.AreEqual(BackendRoleStatus.Disabled, disabled.IsEnabled);
        Assert.AreNotEqual(
            Convert.ToBase64String(created.RowVersion),
            Convert.ToBase64String(disabled.RowVersion));

        // 状态未变化时直接返回，不重复写审计。
        var noop = await service.UpdateRoleStatusAsync(
            adminId,
            created.Id,
            new UpdateRoleStatusRequest
            {
                Status = BackendRoleStatus.Disabled,
                RowVersion = disabled.RowVersion
            });

        Assert.AreEqual(BackendRoleStatus.Disabled, noop.IsEnabled);

        var enabled = await service.UpdateRoleStatusAsync(
            adminId,
            created.Id,
            new UpdateRoleStatusRequest
            {
                Status = BackendRoleStatus.Enabled,
                RowVersion = disabled.RowVersion
            });

        Assert.AreEqual(BackendRoleStatus.Enabled, enabled.IsEnabled);

        dbContext.ChangeTracker.Clear();

        var reloaded = await dbContext.Roles
            .AsNoTracking()
            .SingleAsync(x => x.Id == created.Id);

        Assert.AreEqual(BackendRoleStatus.Enabled, reloaded.IsEnabled);

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.RoleDisable ||
                        x.ActionCode == AuditLogCodes.Actions.RoleEnable)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, audits.Count);
        Assert.AreEqual(AuditLogCodes.Actions.RoleDisable, audits[0].ActionCode);
        Assert.AreEqual(AuditLogCodes.Actions.RoleEnable, audits[1].ActionCode);
        Assert.AreEqual(adminId, audits[0].ActorUserId);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.Role, audits[0].ResourceType);
        Assert.AreEqual("OPS_TEMP", audits[0].ResourceId);
    }

    [TestMethod]
    public async Task CreatePermission_AndQuery_ShouldPersistAuditAndFilterByModule()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var service = CreateService(dbContext);

        var all = await service.GetPermissionsAsync(adminId, null);
        Assert.AreEqual(8, all.Count);

        var dealOnly = await service.GetPermissionsAsync(adminId, "DEAL");
        Assert.AreEqual(1, dealOnly.Count);
        Assert.AreEqual(PlatformPermissionCodes.DealManage, dealOnly[0].PermissionCode);

        var created = await service.CreatePermissionAsync(
            adminId,
            new CreatePermissionRequest
            {
                PermissionCode = "ORDER_EXPORT",
                PermissionName = " 订单数据导出 ",
                ModuleCode = "ORDER",
                Description = " 导出订单明细数据 "
            });

        Assert.IsTrue(created.Id > 0);
        Assert.AreEqual("ORDER_EXPORT", created.PermissionCode);
        Assert.AreEqual("订单数据导出", created.PermissionName);
        Assert.AreEqual("ORDER", created.ModuleCode);
        Assert.AreEqual("导出订单明细数据", created.Description);
        Assert.IsTrue(created.IsEnabled);

        var duplicate = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreatePermissionAsync(
                adminId,
                new CreatePermissionRequest
                {
                    PermissionCode = "ORDER_EXPORT",
                    PermissionName = "重复权限",
                    ModuleCode = "ORDER"
                }));

        Assert.AreEqual("权限编码已存在。", duplicate.Message);

        dbContext.ChangeTracker.Clear();

        var orderPermissions = await service.GetPermissionsAsync(adminId, "ORDER");
        Assert.AreEqual(1, orderPermissions.Count);
        Assert.AreEqual("ORDER_EXPORT", orderPermissions[0].PermissionCode);

        Assert.AreEqual(9, (await service.GetPermissionsAsync(adminId, null)).Count);

        var updated = await service.UpdatePermissionAsync(
            adminId,
            created.Id,
            new UpdatePermissionRequest
            {
                PermissionName = "订单数据导出（增强）",
                Description = "导出订单明细与统计"
            });

        Assert.AreEqual("订单数据导出（增强）", updated.PermissionName);
        Assert.AreEqual("导出订单明细与统计", updated.Description);

        var disabled = await service.UpdatePermissionStatusAsync(
            adminId,
            created.Id,
            new UpdatePermissionStatusRequest { IsEnabled = false });

        Assert.IsFalse(disabled.IsEnabled);

        var enabledAgain = await service.UpdatePermissionStatusAsync(
            adminId,
            created.Id,
            new UpdatePermissionStatusRequest { IsEnabled = true });

        Assert.IsTrue(enabledAgain.IsEnabled);

        dbContext.ChangeTracker.Clear();

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ResourceId == "ORDER_EXPORT")
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(5, audits.Count);
        Assert.AreEqual(AuditLogCodes.Actions.PermissionCreate, audits[0].ActionCode);
        Assert.AreEqual(AuditLogCodes.Actions.PermissionCreate, audits[1].ActionCode);
        Assert.AreEqual(AuditActionResult.Failure, audits[1].ActionResult);
        Assert.AreEqual(AuditLogCodes.Actions.PermissionUpdate, audits[2].ActionCode);
        Assert.AreEqual(AuditLogCodes.Actions.PermissionDisable, audits[3].ActionCode);
        Assert.AreEqual(AuditLogCodes.Actions.PermissionEnable, audits[4].ActionCode);
        Assert.IsTrue(audits.All(x => x.ModuleCode == AuditLogCodes.Modules.Rbac));
        Assert.IsTrue(audits.All(x => x.ResourceType == AuditLogCodes.ResourceTypes.Permission));
    }

    [TestMethod]
    public async Task AssignAndRevokeRolePermission_ShouldPersistAndAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var service = CreateService(dbContext);

        var auditorRoleId = await GetRoleIdAsync(
            dbContext,
            PlatformRoleCodes.PlatformAuditor);
        var systemConfigPermissionId = await GetPermissionIdAsync(
            dbContext,
            PlatformPermissionCodes.SystemConfigManage);

        // 默认映射下平台审核员不含 SYSTEM_CONFIG_MANAGE。
        var initial = await service.GetRolePermissionsAsync(adminId, auditorRoleId);
        Assert.AreEqual(6, initial.Count);
        Assert.IsFalse(
            initial.Any(x => x.PermissionCode == PlatformPermissionCodes.SystemConfigManage));

        var assigned = await service.AssignRolePermissionAsync(
            adminId,
            auditorRoleId,
            new AssignRolePermissionRequest { PermissionId = systemConfigPermissionId });

        Assert.AreEqual(auditorRoleId, assigned.RoleId);
        Assert.AreEqual(systemConfigPermissionId, assigned.PermissionId);
        Assert.AreEqual(PlatformPermissionCodes.SystemConfigManage, assigned.PermissionCode);
        Assert.IsTrue(assigned.IsPermissionEnabled);

        var duplicate = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.AssignRolePermissionAsync(
                adminId,
                auditorRoleId,
                new AssignRolePermissionRequest { PermissionId = systemConfigPermissionId }));

        Assert.AreEqual("角色已拥有该权限。", duplicate.Message);

        var withAssigned = await service.GetRolePermissionsAsync(adminId, auditorRoleId);
        Assert.AreEqual(7, withAssigned.Count);
        Assert.IsTrue(
            withAssigned.Any(x => x.PermissionCode == PlatformPermissionCodes.SystemConfigManage));

        await service.RevokeRolePermissionAsync(
            adminId,
            auditorRoleId,
            systemConfigPermissionId);

        var afterRevoke = await service.GetRolePermissionsAsync(adminId, auditorRoleId);
        Assert.AreEqual(6, afterRevoke.Count);
        Assert.IsFalse(
            afterRevoke.Any(x => x.PermissionCode == PlatformPermissionCodes.SystemConfigManage));

        // 撤销不存在的关联抛出 KeyNotFoundException，且不写审计。
        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => service.RevokeRolePermissionAsync(
                adminId,
                auditorRoleId,
                systemConfigPermissionId));

        dbContext.ChangeTracker.Clear();

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.RolePermissionAssign ||
                        x.ActionCode == AuditLogCodes.Actions.RolePermissionRevoke)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, audits.Count);
        Assert.AreEqual(AuditLogCodes.Actions.RolePermissionAssign, audits[0].ActionCode);
        Assert.AreEqual(AuditLogCodes.Actions.RolePermissionRevoke, audits[1].ActionCode);
        Assert.AreEqual("PLATFORM_AUDITOR", audits[0].ResourceId);
        Assert.AreEqual("PLATFORM_AUDITOR", audits[1].ResourceId);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.Role, audits[0].ResourceType);
        Assert.AreEqual(adminId, audits[0].ActorUserId);
        StringAssert.Contains(audits[0].ActionSummary, "SYSTEM_CONFIG_MANAGE");
        StringAssert.Contains(audits[1].ActionSummary, "SYSTEM_CONFIG_MANAGE");
    }

    [TestMethod]
    public async Task AssignAndRevokeUserRole_ShouldPersistAndAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var targetUserId = await RbacTestHelper.CreateUserAsync(dbContext, "待授权用户");
        var service = CreateService(dbContext);

        var auditorRoleId = await GetRoleIdAsync(
            dbContext,
            PlatformRoleCodes.PlatformAuditor);

        var assigned = await service.AssignUserRoleAsync(
            adminId,
            targetUserId,
            new AssignUserRoleRequest { RoleId = auditorRoleId });

        Assert.AreEqual(targetUserId, assigned.UserId);
        Assert.AreEqual(auditorRoleId, assigned.RoleId);
        Assert.AreEqual(PlatformRoleCodes.PlatformAuditor, assigned.RoleCode);
        Assert.AreEqual("平台审核员", assigned.RoleName);
        Assert.AreEqual(BackendRoleStatus.Enabled, assigned.RoleStatus);
        Assert.AreEqual(adminId, assigned.AssignedByUserId);
        Assert.IsTrue(assigned.AssignedAt > DateTime.UtcNow.AddMinutes(-5));

        var duplicate = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.AssignUserRoleAsync(
                adminId,
                targetUserId,
                new AssignUserRoleRequest { RoleId = auditorRoleId }));

        Assert.AreEqual("用户已分配该角色。", duplicate.Message);

        var userRoles = await service.GetUserRolesAsync(adminId, targetUserId);
        Assert.AreEqual(1, userRoles.Count);
        Assert.AreEqual(PlatformRoleCodes.PlatformAuditor, userRoles[0].RoleCode);

        await service.RevokeUserRoleAsync(adminId, targetUserId, auditorRoleId);

        var afterRevoke = await service.GetUserRolesAsync(adminId, targetUserId);
        Assert.AreEqual(0, afterRevoke.Count);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => service.RevokeUserRoleAsync(adminId, targetUserId, auditorRoleId));

        // 不存在的用户查询角色抛出 KeyNotFoundException。
        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => service.GetUserRolesAsync(adminId, 999_999L));

        dbContext.ChangeTracker.Clear();

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.UserRoleAssign ||
                        x.ActionCode == AuditLogCodes.Actions.UserRoleRevoke)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, audits.Count);
        Assert.AreEqual(AuditLogCodes.Actions.UserRoleAssign, audits[0].ActionCode);
        Assert.AreEqual(AuditLogCodes.Actions.UserRoleRevoke, audits[1].ActionCode);
        Assert.IsTrue(audits.All(x => x.ModuleCode == AuditLogCodes.Modules.Rbac));
        Assert.IsTrue(audits.All(x => x.ResourceType == AuditLogCodes.ResourceTypes.User));
        Assert.IsTrue(audits.All(x => x.ResourceId == targetUserId.ToString()));
        Assert.IsTrue(audits.All(x => x.ActorUserId == adminId));
        Assert.IsTrue(audits.All(x => x.ActionResult == AuditActionResult.Success));
    }

    [TestMethod]
    public async Task Operations_WithoutRbacManagePermission_ShouldBeDeniedAndAuditFailure()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;

        // 默认映射下平台审核员不含 RBAC_MANAGE。
        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var service = CreateService(dbContext);

        var rolesDenied = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetRolesAsync(auditorId));

        Assert.AreEqual("无权管理后台角色与权限。", rolesDenied.Message);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.CreateRoleAsync(
                auditorId,
                new CreateRoleRequest
                {
                    RoleCode = "OPS_UNKNOWN",
                    RoleName = "审核员越权创建"
                }));

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.CreatePermissionAsync(
                auditorId,
                new CreatePermissionRequest
                {
                    PermissionCode = "OPS_UNKNOWN",
                    PermissionName = "审核员越权创建权限",
                    ModuleCode = "OPS"
                }));

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.AssignUserRoleAsync(
                auditorId,
                auditorId,
                new AssignUserRoleRequest { RoleId = 1 }));

        dbContext.ChangeTracker.Clear();

        // 被拒绝的建角色/建权限请求不得落库。
        Assert.AreEqual(2, await dbContext.Roles.CountAsync());
        Assert.AreEqual(8, await dbContext.Permissions.CountAsync());

        var failures = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Failure)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(4, failures.Count);
        Assert.AreEqual(AuditLogCodes.Actions.RbacQuery, failures[0].ActionCode);
        Assert.AreEqual(AuditLogCodes.Actions.RoleCreate, failures[1].ActionCode);
        Assert.AreEqual(AuditLogCodes.Actions.PermissionCreate, failures[2].ActionCode);
        Assert.AreEqual(AuditLogCodes.Actions.UserRoleAssign, failures[3].ActionCode);

        foreach (var failure in failures)
        {
            Assert.AreEqual(AuditLogCodes.Modules.Rbac, failure.ModuleCode);
            Assert.AreEqual(AuditOperatorType.NormalUser, failure.ActorType);
            Assert.AreEqual(auditorId, failure.ActorUserId);
        }
    }

    [TestMethod]
    public async Task Operations_WithDisabledRoleOrPermission_ShouldBeDenied()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var service = CreateService(dbContext);

        // 先确认管理员可正常访问。
        Assert.AreEqual(2, (await service.GetRolesAsync(adminId)).Count);

        // 禁用平台管理员角色后，角色不参与权限判定。
        await dbContext.Roles
            .Where(x => x.RoleCode == PlatformRoleCodes.PlatformAdmin)
            .ExecuteUpdateAsync(x => x.SetProperty(
                role => role.IsEnabled,
                BackendRoleStatus.Disabled));

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetRolesAsync(adminId));

        // 恢复角色启用，改为禁用 RBAC_MANAGE 权限本身。
        await dbContext.Roles
            .Where(x => x.RoleCode == PlatformRoleCodes.PlatformAdmin)
            .ExecuteUpdateAsync(x => x.SetProperty(
                role => role.IsEnabled,
                BackendRoleStatus.Enabled));

        await dbContext.Permissions
            .Where(x => x.PermissionCode == PlatformPermissionCodes.RbacManage)
            .ExecuteUpdateAsync(x => x.SetProperty(
                permission => permission.IsEnabled,
                false));

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetRolesAsync(adminId));

        var failures = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Failure)
            .ToListAsync();

        Assert.AreEqual(2, failures.Count);
        Assert.IsTrue(failures.All(x => x.ActionCode == AuditLogCodes.Actions.RbacQuery));
    }

    [TestMethod]
    public async Task Operations_WithDisabledOrMissingOperator_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var disabledAdminId = await RbacTestHelper.CreateAdminAsync(
            dbContext,
            "禁用管理员",
            UserStatus.Disabled);
        var service = CreateService(dbContext);

        var disabledException = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.GetRolesAsync(disabledAdminId));

        Assert.AreEqual("操作人账户不可用。", disabledException.Message);

        var missingException = await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => service.GetRolesAsync(999_999L));

        Assert.AreEqual("操作人不存在。", missingException.Message);

        // 账户校验失败发生在权限判定之前，不产生失败审计。
        Assert.AreEqual(0, await dbContext.AuditLogs.CountAsync());
    }

    [TestMethod]
    public async Task GetMyPermissions_ShouldReturnOnlyEnabledPermissionsFromEnabledRoles()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var normalId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");
        var service = CreateService(dbContext);

        // 平台管理员：默认持有全部 8 个权限码。
        var adminPermissions = await service.GetMyPermissionsAsync(adminId);
        CollectionAssert.AreEquivalent(
            PlatformPermissionCodes.All.ToList(),
            adminPermissions.PermissionCodes.ToList());
        CollectionAssert.AreEqual(
            new[] { PlatformRoleCodes.PlatformAdmin },
            adminPermissions.RoleCodes.ToList());

        // 平台审核员：6 个权限码，不含 RBAC_MANAGE 与 SYSTEM_CONFIG_MANAGE；
        // 查询自身权限不要求 RBAC_MANAGE。
        var auditorPermissions = await service.GetMyPermissionsAsync(auditorId);
        CollectionAssert.AreEquivalent(
            new[]
            {
                PlatformPermissionCodes.VehicleAudit,
                PlatformPermissionCodes.DriverAudit,
                PlatformPermissionCodes.FreightAudit,
                PlatformPermissionCodes.DealManage,
                PlatformPermissionCodes.AuditLogView,
                PlatformPermissionCodes.FileManage
            },
            auditorPermissions.PermissionCodes.ToList());
        Assert.IsFalse(auditorPermissions.PermissionCodes.Contains(PlatformPermissionCodes.RbacManage));
        Assert.IsFalse(
            auditorPermissions.PermissionCodes.Contains(PlatformPermissionCodes.SystemConfigManage));
        CollectionAssert.AreEqual(
            new[] { PlatformRoleCodes.PlatformAuditor },
            auditorPermissions.RoleCodes.ToList());

        // 普通用户无后台角色：权限码与角色码均为空集合。
        var normalPermissions = await service.GetMyPermissionsAsync(normalId);
        Assert.AreEqual(0, normalPermissions.PermissionCodes.Count);
        Assert.AreEqual(0, normalPermissions.RoleCodes.Count);

        // 禁用角色后不再贡献权限。
        await dbContext.Roles
            .Where(x => x.RoleCode == PlatformRoleCodes.PlatformAuditor)
            .ExecuteUpdateAsync(x => x.SetProperty(
                role => role.IsEnabled,
                BackendRoleStatus.Disabled));
        dbContext.ChangeTracker.Clear();

        var afterRoleDisabled = await service.GetMyPermissionsAsync(auditorId);
        Assert.AreEqual(0, afterRoleDisabled.PermissionCodes.Count);
        Assert.AreEqual(0, afterRoleDisabled.RoleCodes.Count);

        // 恢复角色但禁用单个权限：该权限从结果中移除。
        await dbContext.Roles
            .Where(x => x.RoleCode == PlatformRoleCodes.PlatformAuditor)
            .ExecuteUpdateAsync(x => x.SetProperty(
                role => role.IsEnabled,
                BackendRoleStatus.Enabled));
        await dbContext.Permissions
            .Where(x => x.PermissionCode == PlatformPermissionCodes.VehicleAudit)
            .ExecuteUpdateAsync(x => x.SetProperty(
                permission => permission.IsEnabled,
                false));
        dbContext.ChangeTracker.Clear();

        var afterPermissionDisabled = await service.GetMyPermissionsAsync(auditorId);
        Assert.AreEqual(5, afterPermissionDisabled.PermissionCodes.Count);
        Assert.IsFalse(
            afterPermissionDisabled.PermissionCodes.Contains(PlatformPermissionCodes.VehicleAudit));

        // 查询自身权限属于只读操作，不产生审计日志。
        Assert.AreEqual(0, await dbContext.AuditLogs.CountAsync());
    }

    [TestMethod]
    public async Task GetMyPermissions_WithMissingOrUnavailableUser_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var disabledId = await RbacTestHelper.CreateUserAsync(
            dbContext,
            "禁用用户",
            UserStatus.Disabled);
        var service = CreateService(dbContext);

        var missingException = await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => service.GetMyPermissionsAsync(999_999L));
        Assert.AreEqual("操作人不存在。", missingException.Message);

        var disabledException = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.GetMyPermissionsAsync(disabledId));
        Assert.AreEqual("操作人账户不可用。", disabledException.Message);
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
