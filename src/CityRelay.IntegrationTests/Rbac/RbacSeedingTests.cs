using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Services.Rbac;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Rbac;

/// <summary>
/// 后台角色与权限初始化种子集成测试（RBAC）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class RbacSeedingTests
{
    [TestMethod]
    public async Task Seed_ShouldCreateDefaultRolesPermissionsAndMappings_Idempotently()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;

        await RbacTestHelper.SeedAsync(dbContext);
        dbContext.ChangeTracker.Clear();

        var roles = await dbContext.Roles.AsNoTracking().ToListAsync();

        Assert.AreEqual(2, roles.Count);

        var admin = roles.Single(x => x.RoleCode == PlatformRoleCodes.PlatformAdmin);
        var auditor = roles.Single(x => x.RoleCode == PlatformRoleCodes.PlatformAuditor);

        Assert.IsTrue(admin.IsSystem);
        Assert.IsTrue(auditor.IsSystem);
        Assert.AreEqual(BackendRoleStatus.Enabled, admin.IsEnabled);
        Assert.AreEqual(BackendRoleStatus.Enabled, auditor.IsEnabled);

        var permissions = await dbContext.Permissions.AsNoTracking().ToListAsync();

        Assert.AreEqual(8, permissions.Count);
        Assert.IsTrue(permissions.All(x => x.IsEnabled));
        CollectionAssert.AreEquivalent(
            PlatformPermissionCodes.All.ToArray(),
            permissions.Select(x => x.PermissionCode).ToArray());

        var adminPermissionCodes = await (
                from rolePermission in dbContext.RolePermissions.AsNoTracking()
                join permission in dbContext.Permissions.AsNoTracking()
                    on rolePermission.PermissionId equals permission.Id
                where rolePermission.RoleId == admin.Id
                select permission.PermissionCode)
            .ToListAsync();

        Assert.AreEqual(8, adminPermissionCodes.Count);

        var auditorPermissionCodes = await (
                from rolePermission in dbContext.RolePermissions.AsNoTracking()
                join permission in dbContext.Permissions.AsNoTracking()
                    on rolePermission.PermissionId equals permission.Id
                where rolePermission.RoleId == auditor.Id
                select permission.PermissionCode)
            .ToListAsync();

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
            auditorPermissionCodes.ToArray());
        Assert.IsFalse(auditorPermissionCodes.Contains(PlatformPermissionCodes.SystemConfigManage));
        Assert.IsFalse(auditorPermissionCodes.Contains(PlatformPermissionCodes.RbacManage));

        // 种子数据写入不属于管理员操作，不产生审计日志。
        Assert.AreEqual(0, await dbContext.AuditLogs.CountAsync());

        // 幂等：重复执行不产生重复记录。
        await RbacTestHelper.SeedAsync(dbContext);
        dbContext.ChangeTracker.Clear();

        Assert.AreEqual(2, await dbContext.Roles.CountAsync());
        Assert.AreEqual(8, await dbContext.Permissions.CountAsync());
        Assert.AreEqual(14, await dbContext.RolePermissions.CountAsync());
        Assert.AreEqual(0, await dbContext.AuditLogs.CountAsync());
    }

    [TestMethod]
    public async Task Seed_ShouldNotRestoreRevokedDefaultPermission()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;

        await RbacTestHelper.SeedAsync(dbContext);
        dbContext.ChangeTracker.Clear();

        var auditorRoleId = await dbContext.Roles
            .Where(x => x.RoleCode == PlatformRoleCodes.PlatformAuditor)
            .Select(x => x.Id)
            .SingleAsync();

        var filePermissionId = await dbContext.Permissions
            .Where(x => x.PermissionCode == PlatformPermissionCodes.FileManage)
            .Select(x => x.Id)
            .SingleAsync();

        await dbContext.RolePermissions
            .Where(x => x.RoleId == auditorRoleId && x.PermissionId == filePermissionId)
            .ExecuteDeleteAsync();

        await RbacTestHelper.SeedAsync(dbContext);

        var restored = await dbContext.RolePermissions
            .AsNoTracking()
            .AnyAsync(x => x.RoleId == auditorRoleId && x.PermissionId == filePermissionId);

        Assert.IsFalse(restored);
    }

    [TestMethod]
    public async Task Seed_WithBootstrapAdminUserIds_ShouldAssignAdminRoleAndAuditOnce()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;

        var userId = await RbacTestHelper.CreateUserAsync(dbContext, "首个管理员");

        await RbacTestHelper.SeedAsync(
            dbContext,
            bootstrapAdminUserIds: [userId, 999_999L, userId]);

        dbContext.ChangeTracker.Clear();

        var adminRoleId = await dbContext.Roles
            .Where(x => x.RoleCode == PlatformRoleCodes.PlatformAdmin)
            .Select(x => x.Id)
            .SingleAsync();

        var userRole = await dbContext.UserRoles
            .AsNoTracking()
            .SingleAsync(x => x.UserId == userId);

        Assert.AreEqual(adminRoleId, userRole.RoleId);
        Assert.IsNull(userRole.AssignedByUserId);

        var audit = await dbContext.AuditLogs.AsNoTracking().SingleAsync();

        Assert.AreEqual(AuditLogCodes.Modules.Rbac, audit.ModuleCode);
        Assert.AreEqual(AuditLogCodes.Actions.UserRoleAssign, audit.ActionCode);
        Assert.AreEqual(AuditOperatorType.System, audit.ActorType);
        Assert.IsNull(audit.ActorUserId);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.User, audit.ResourceType);
        Assert.AreEqual(userId.ToString(), audit.ResourceId);
        Assert.AreEqual(AuditActionResult.Success, audit.ActionResult);

        // 重复执行不重复授予，也不重复写审计。
        await RbacTestHelper.SeedAsync(
            dbContext,
            bootstrapAdminUserIds: [userId]);

        Assert.AreEqual(1, await dbContext.UserRoles.CountAsync());
        Assert.AreEqual(1, await dbContext.AuditLogs.CountAsync());
    }

    [TestMethod]
    public void ParseUserIds_ShouldParseAndIgnoreInvalidItems()
    {
        CollectionAssert.AreEqual(
            new long[] { 1, 2, 4 },
            RbacSeeder.ParseUserIds("1, 2;abc ,0,-3, 4").ToArray());

        Assert.AreEqual(0, RbacSeeder.ParseUserIds(null).Count);
        Assert.AreEqual(0, RbacSeeder.ParseUserIds("   ").Count);
        Assert.AreEqual(0, RbacSeeder.ParseUserIds("abc, 0, -1").Count);
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
