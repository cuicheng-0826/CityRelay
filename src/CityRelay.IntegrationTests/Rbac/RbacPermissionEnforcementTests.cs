using CityRelay.Application.Audits.Models;
using CityRelay.Application.Deals.Models;
using CityRelay.Application.Drivers.Models;
using CityRelay.Application.Files.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Drivers;
using CityRelay.Infrastructure.Services.Freights;
using CityRelay.Infrastructure.Services.Vehicles;
using CityRelay.IntegrationTests.Deals;
using CityRelay.IntegrationTests.Files;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Rbac;

/// <summary>
/// 后台接口按权限码判定与拒绝审计的集成测试（RBAC）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class RbacPermissionEnforcementTests
{
    private static async Task RevokePermissionFromRoleAsync(
        CityRelayDbContext dbContext,
        string roleCode,
        string permissionCode)
    {
        var roleId = await dbContext.Roles
            .AsNoTracking()
            .Where(x => x.RoleCode == roleCode)
            .Select(x => x.Id)
            .SingleAsync();

        var permissionId = await dbContext.Permissions
            .AsNoTracking()
            .Where(x => x.PermissionCode == permissionCode)
            .Select(x => x.Id)
            .SingleAsync();

        await dbContext.RolePermissions
            .Where(x => x.RoleId == roleId && x.PermissionId == permissionId)
            .ExecuteDeleteAsync();

        dbContext.ChangeTracker.Clear();
    }

    [TestMethod]
    public async Task VehicleAuditOperations_ShouldRequireVehicleAuditPermission()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext, "车辆审核员");
        var normalId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");
        var service = new VehicleAuditService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext));

        // 默认映射下平台审核员持有 VEHICLE_AUDIT。
        var allowed = await service.GetPendingPageAsync(auditorId, 1, 10);
        Assert.AreEqual(0, allowed.TotalCount);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetPendingPageAsync(normalId, 1, 10));

        await RevokePermissionFromRoleAsync(
            dbContext,
            PlatformRoleCodes.PlatformAuditor,
            PlatformPermissionCodes.VehicleAudit);

        var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetPendingPageAsync(auditorId, 1, 10));

        Assert.AreEqual("无权执行车辆审核操作。", exception.Message);

        dbContext.ChangeTracker.Clear();

        var failures = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Failure)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, failures.Count);
        Assert.AreEqual(normalId, failures[0].ActorUserId);
        Assert.AreEqual(auditorId, failures[1].ActorUserId);

        foreach (var failure in failures)
        {
            Assert.AreEqual(AuditLogCodes.Modules.Vehicle, failure.ModuleCode);
            Assert.AreEqual(AuditLogCodes.Actions.AccessDenied, failure.ActionCode);
            Assert.AreEqual(AuditLogCodes.ResourceTypes.Vehicle, failure.ResourceType);
            Assert.AreEqual(AuditOperatorType.NormalUser, failure.ActorType);
            StringAssert.Contains(failure.ActionSummary, "VEHICLE_AUDIT");
        }
    }

    [TestMethod]
    public async Task FreightAuditOperations_ShouldRequireFreightAuditPermission()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext, "货源审核员");
        var normalId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");
        var service = new FreightAuditService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext));

        var allowed = await service.GetPendingAuditsAsync(auditorId, 1, 10);
        Assert.AreEqual(0, allowed.TotalCount);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetPendingAuditsAsync(normalId, 1, 10));

        await RevokePermissionFromRoleAsync(
            dbContext,
            PlatformRoleCodes.PlatformAuditor,
            PlatformPermissionCodes.FreightAudit);

        var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.GetPendingAuditsAsync(auditorId, 1, 10));

        Assert.AreEqual("无权执行货源审核操作。", exception.Message);

        dbContext.ChangeTracker.Clear();

        var failures = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Failure)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, failures.Count);

        foreach (var failure in failures)
        {
            Assert.AreEqual(AuditLogCodes.Modules.Freight, failure.ModuleCode);
            Assert.AreEqual(AuditLogCodes.Actions.AccessDenied, failure.ActionCode);
            Assert.AreEqual(AuditLogCodes.ResourceTypes.Freight, failure.ResourceType);
            Assert.AreEqual(AuditOperatorType.NormalUser, failure.ActorType);
            StringAssert.Contains(failure.ActionSummary, "FREIGHT_AUDIT");
        }
    }

    [TestMethod]
    public async Task DealDisposal_ShouldRequireDealManagePermission()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);
        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext, "成交处置审核员");
        var service = DealTestHelper.CreateDealService(dbContext);

        await service.RequestCloseAsync(
            scenario.PublisherUserId,
            scenario.DealId,
            new RequestDealCloseRequest { Reason = "双方协商解除" });

        // 撤销平台审核员的 DEAL_MANAGE 后，成交处置被拒绝。
        await RevokePermissionFromRoleAsync(
            dbContext,
            PlatformRoleCodes.PlatformAuditor,
            PlatformPermissionCodes.DealManage);

        var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.ConfirmCloseAsync(
                auditorId,
                scenario.DealId,
                new ConfirmDealCloseRequest { Reason = "确认解除" }));

        Assert.AreEqual("无权执行成交管理操作。", exception.Message);

        var deal = await DealTestHelper.GetDealAsync(dbContext, scenario.DealId);
        Assert.AreEqual(FreightDealStatus.CancellationPending, deal.DealStatus);

        var failure = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x => x.ActionCode == AuditLogCodes.Actions.AccessDenied);

        Assert.AreEqual(AuditLogCodes.Modules.Deal, failure.ModuleCode);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.Deal, failure.ResourceType);
        Assert.AreEqual(AuditOperatorType.NormalUser, failure.ActorType);
        Assert.AreEqual(auditorId, failure.ActorUserId);
        Assert.AreEqual(AuditActionResult.Failure, failure.ActionResult);
        StringAssert.Contains(failure.ActionSummary, "DEAL_MANAGE");
    }

    [TestMethod]
    public async Task FileOperations_ShouldFollowFileManageAndAdminDualCondition()
    {
        EnsureConfigured();

        var rootPath = FileTestHelper.CreateTempRoot();

        try
        {
            await using var testDb = await SqlServerTestDatabase.CreateAsync();
            var dbContext = testDb.DbContext;
            var options = FileTestHelper.CreateOptions(rootPath);

            var ownerId = await RbacTestHelper.CreateUserAsync(dbContext, "上传者");
            var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext, "文件审核员");
            var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");
            var normalId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");

            var service = FileTestHelper.CreateFileService(dbContext, options);
            var uploaded = await service.UploadAsync(
                ownerId,
                FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes));

            // 审核员持 FILE_MANAGE：可读取非本人文件元数据并可查询全量列表。
            var metadata = await service.GetAsync(auditorId, uploaded.Id);
            Assert.AreEqual(uploaded.FileNo, metadata.FileNo);

            var backendList = await service.GetListAsync(
                auditorId,
                new FileQueryRequest());
            Assert.AreEqual(1, backendList.TotalCount);

            // 普通用户非上传者且无 FILE_MANAGE：读取被拒绝，列表仅返回本人文件。
            await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
                () => service.GetAsync(normalId, uploaded.Id));

            var normalList = await service.GetListAsync(
                normalId,
                new FileQueryRequest());
            Assert.AreEqual(0, normalList.TotalCount);

            // 审核员虽有 FILE_MANAGE 但不是平台管理员：不能删除他人文件。
            await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
                () => service.DeleteAsync(auditorId, uploaded.Id));

            // 平台管理员同时满足角色与权限条件：删除成功。
            await service.DeleteAsync(adminId, uploaded.Id);

            dbContext.ChangeTracker.Clear();

            var record = await dbContext.FileRecords
                .AsNoTracking()
                .SingleAsync(x => x.Id == uploaded.Id);

            Assert.AreEqual(FileStatus.Deleted, record.FileStatus);
            Assert.IsNotNull(record.DeletedAt);

            var deleteAudits = await dbContext.AuditLogs
                .AsNoTracking()
                .Where(x => x.ActionCode == AuditLogCodes.Actions.FileDelete)
                .OrderBy(x => x.Id)
                .ToListAsync();

            Assert.AreEqual(2, deleteAudits.Count);

            // 审核员删除被拒绝：失败审计。
            Assert.AreEqual(AuditActionResult.Failure, deleteAudits[0].ActionResult);
            Assert.AreEqual(auditorId, deleteAudits[0].ActorUserId);
            Assert.AreEqual(uploaded.FileNo, deleteAudits[0].ResourceId);

            // 管理员删除成功：成功审计，操作人类型为平台后台管理员。
            Assert.AreEqual(AuditActionResult.Success, deleteAudits[1].ActionResult);
            Assert.AreEqual(adminId, deleteAudits[1].ActorUserId);
            Assert.AreEqual(AuditOperatorType.PlatformAdmin, deleteAudits[1].ActorType);
            Assert.AreEqual(uploaded.FileNo, deleteAudits[1].ResourceId);
        }
        finally
        {
            FileTestHelper.CleanupTempRoot(rootPath);
        }
    }

    [TestMethod]
    public async Task FileDelete_ByAdminWithoutFileManagePermission_ShouldBeDenied()
    {
        EnsureConfigured();

        var rootPath = FileTestHelper.CreateTempRoot();

        try
        {
            await using var testDb = await SqlServerTestDatabase.CreateAsync();
            var dbContext = testDb.DbContext;
            var options = FileTestHelper.CreateOptions(rootPath);

            var ownerId = await RbacTestHelper.CreateUserAsync(dbContext, "上传者");
            var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");

            var service = FileTestHelper.CreateFileService(dbContext, options);
            var uploaded = await service.UploadAsync(
                ownerId,
                FileTestHelper.CreateUploadRequest(FileTestHelper.PngBytes));

            // 仅保留平台管理员角色、撤销 FILE_MANAGE：双重条件不满足，删除被拒绝。
            await RevokePermissionFromRoleAsync(
                dbContext,
                PlatformRoleCodes.PlatformAdmin,
                PlatformPermissionCodes.FileManage);

            var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
                () => service.DeleteAsync(adminId, uploaded.Id));

            Assert.AreEqual("无权删除该文件。", exception.Message);

            dbContext.ChangeTracker.Clear();

            var record = await dbContext.FileRecords
                .AsNoTracking()
                .SingleAsync(x => x.Id == uploaded.Id);

            Assert.AreEqual(FileStatus.Active, record.FileStatus);
            Assert.IsNull(record.DeletedAt);

            var failure = await dbContext.AuditLogs
                .AsNoTracking()
                .SingleAsync(x => x.ActionCode == AuditLogCodes.Actions.FileDelete &&
                                  x.ActionResult == AuditActionResult.Failure);

            Assert.AreEqual(adminId, failure.ActorUserId);
            Assert.AreEqual(uploaded.FileNo, failure.ResourceId);
        }
        finally
        {
            FileTestHelper.CleanupTempRoot(rootPath);
        }
    }

    [TestMethod]
    public async Task AuditLogQuery_ShouldRequireAuditLogViewPermission()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext, "审计查询员");
        var normalId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");
        var service = new AuditLogService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext));

        // 默认映射下平台审核员持有 AUDIT_LOG_VIEW。
        var page = await service.QueryAsync(auditorId, new AuditLogQueryRequest());
        Assert.AreEqual(0, page.TotalCount);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.QueryAsync(normalId, new AuditLogQueryRequest()));

        await RevokePermissionFromRoleAsync(
            dbContext,
            PlatformRoleCodes.PlatformAuditor,
            PlatformPermissionCodes.AuditLogView);

        var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.QueryAsync(auditorId, new AuditLogQueryRequest()));

        Assert.AreEqual("无权查询审计日志。", exception.Message);

        dbContext.ChangeTracker.Clear();

        var failures = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionResult == AuditActionResult.Failure)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, failures.Count);

        foreach (var failure in failures)
        {
            Assert.AreEqual(AuditLogCodes.Modules.AuditLog, failure.ModuleCode);
            Assert.AreEqual(AuditLogCodes.Actions.AuditLogQuery, failure.ActionCode);
            Assert.AreEqual(AuditLogCodes.ResourceTypes.AuditLog, failure.ResourceType);
            Assert.AreEqual(AuditOperatorType.NormalUser, failure.ActorType);
        }

        Assert.AreEqual(normalId, failures[0].ActorUserId);
        Assert.AreEqual(auditorId, failures[1].ActorUserId);
    }

    [TestMethod]
    public async Task DriverStatusChangeByPlatform_ShouldRequireDriverAuditPermission_AndAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var ownerId = await RbacTestHelper.CreateUserAsync(dbContext, "司机用户");
        var readerAuditorId = await RbacTestHelper.CreateAuditorAsync(dbContext, "司机审核员");
        var normalId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");

        var service = new DriverManagementService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext));

        var driverId = await service.CreateAsync(
            ownerId,
            new CreateDriverRequest { DriverName = "张三" });

        dbContext.ChangeTracker.Clear();

        var rowVersion = await dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.Id == driverId)
            .Select(x => x.RowVersion)
            .SingleAsync();

        // 无 DRIVER_AUDIT 权限的用户被拒绝。
        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.ChangeStatusByPlatformAsync(
                normalId,
                driverId,
                DriverStatus.Disabled,
                rowVersion));

        // 平台侧只支持禁用与恢复正常，注销等其他状态被拒绝。
        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.ChangeStatusByPlatformAsync(
                readerAuditorId,
                driverId,
                DriverStatus.Cancelled,
                rowVersion));

        // 审核员禁用成功并写成功审计。
        await service.ChangeStatusByPlatformAsync(
            readerAuditorId,
            driverId,
            DriverStatus.Disabled,
            rowVersion);

        dbContext.ChangeTracker.Clear();

        var disabled = await dbContext.Drivers
            .AsNoTracking()
            .SingleAsync(x => x.Id == driverId);

        Assert.AreEqual(DriverStatus.Disabled, disabled.DriverStatus);

        var disabledRowVersion = await dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.Id == driverId)
            .Select(x => x.RowVersion)
            .SingleAsync();

        await service.ChangeStatusByPlatformAsync(
            readerAuditorId,
            driverId,
            DriverStatus.Normal,
            disabledRowVersion);

        dbContext.ChangeTracker.Clear();

        var restored = await dbContext.Drivers
            .AsNoTracking()
            .SingleAsync(x => x.Id == driverId);

        Assert.AreEqual(DriverStatus.Normal, restored.DriverStatus);

        var successAudits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.ActionCode == AuditLogCodes.Actions.DriverStatusChange &&
                        x.ActionResult == AuditActionResult.Success)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, successAudits.Count);
        StringAssert.Contains(successAudits[0].ActionSummary, "禁用");
        StringAssert.Contains(successAudits[1].ActionSummary, "为正常状态");

        foreach (var audit in successAudits)
        {
            Assert.AreEqual(AuditLogCodes.Modules.Driver, audit.ModuleCode);
            Assert.AreEqual(AuditLogCodes.ResourceTypes.Driver, audit.ResourceType);
            Assert.AreEqual(disabled.DriverNo, audit.ResourceId);
            Assert.AreEqual(readerAuditorId, audit.ActorUserId);
            Assert.AreEqual(AuditOperatorType.PlatformAdmin, audit.ActorType);
        }

        var failure = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x => x.ActionResult == AuditActionResult.Failure);

        Assert.AreEqual(AuditLogCodes.Modules.Driver, failure.ModuleCode);
        Assert.AreEqual(AuditLogCodes.Actions.AccessDenied, failure.ActionCode);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.Driver, failure.ResourceType);
        Assert.AreEqual(AuditOperatorType.NormalUser, failure.ActorType);
        Assert.AreEqual(normalId, failure.ActorUserId);
        StringAssert.Contains(failure.ActionSummary, "DRIVER_AUDIT");
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
