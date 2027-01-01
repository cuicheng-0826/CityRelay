using CityRelay.Application.Vehicles.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Configs;
using CityRelay.Infrastructure.Services.Vehicles;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Vehicles;

/// <summary>
/// 车辆资料审核服务集成测试（DB05）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class VehicleAuditServiceTests
{
    private static VehicleAuditService CreateService(
        CityRelayDbContext dbContext)
    {
        return new VehicleAuditService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext),
            new SystemConfigurationReader(dbContext));
    }

    private static async Task SeedManualAuditAsync(
        CityRelayDbContext dbContext,
        string configValue = "true")
    {
        var now = DateTime.UtcNow;

        dbContext.SystemConfigurations.Add(new SystemConfiguration
        {
            ConfigKey = SystemConfigurationReader.VehicleProfileManualAuditKey,
            ConfigValue = configValue,
            ConfigGroup = "AUDIT",
            ConfigDescription = "车辆资料人工审核开关",
            IsEnabled = true,
            CreatedAt = now,
            UpdatedAt = now
        });

        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();
    }

    private static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname = "车辆审核测试用户")
    {
        var now = DateTime.UtcNow;

        var user = new User
        {
            UserNo = Guid.NewGuid().ToString("N"),
            Nickname = nickname,
            UserStatus = UserStatus.Normal,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        return user.Id;
    }

    private static async Task<long> CreateVehicleAsync(
        CityRelayDbContext dbContext,
        long ownerUserId,
        VehicleAuditStatus auditStatus = VehicleAuditStatus.NotSubmitted)
    {
        var now = DateTime.UtcNow;
        var plate = $"测{Guid.NewGuid():N}"[..18];

        var vehicle = new Vehicle
        {
            VehicleNo = Guid.NewGuid().ToString("N"),
            OwnerUserId = ownerUserId,
            PlateNumber = plate,
            PlateNumberNormalized = plate.ToUpperInvariant(),
            VehicleType = VehicleType.Flatbed,
            VehicleStatus = VehicleStatus.Normal,
            AuditStatus = auditStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Vehicles.Add(vehicle);
        await dbContext.SaveChangesAsync();

        return vehicle.Id;
    }

    private static async Task<byte[]> GetRowVersionAsync(
        CityRelayDbContext dbContext,
        long vehicleId)
    {
        return await dbContext.Vehicles
            .AsNoTracking()
            .Where(x => x.Id == vehicleId)
            .Select(x => x.RowVersion)
            .SingleAsync();
    }

    [TestMethod]
    public async Task Submit_ThenApprove_ShouldUpdateVehicleAndWriteHistory()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        await SeedManualAuditAsync(dbContext);


        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);

        // 提交审核。
        await service.SubmitAsync(
            ownerUserId,
            vehicleId,
            new SubmitVehicleAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, vehicleId)
            });

        var vehicle = await dbContext.Vehicles.SingleAsync(x => x.Id == vehicleId);

        Assert.AreEqual(VehicleAuditStatus.Pending, vehicle.AuditStatus);

        var submitRecords = await dbContext.VehicleAuditRecords
            .Where(x => x.VehicleId == vehicleId)
            .ToListAsync();

        Assert.AreEqual(1, submitRecords.Count);
        Assert.AreEqual(AuditActionType.Submitted, submitRecords[0].AuditAction);
        Assert.AreEqual(
            (byte)VehicleAuditStatus.NotSubmitted,
            submitRecords[0].PreviousAuditStatus);
        Assert.AreEqual(
            (byte)VehicleAuditStatus.Pending,
            submitRecords[0].CurrentAuditStatus);
        Assert.AreEqual(
            AuditOperatorType.NormalUser,
            submitRecords[0].OperatorType);
        Assert.AreEqual(ownerUserId, submitRecords[0].OperatorUserId);

        // 审核通过。
        dbContext.ChangeTracker.Clear();

        await service.ApproveAsync(
            auditorUserId,
            vehicleId,
            new ReviewVehicleRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, vehicleId),
                AuditRemark = "资料齐全"
            });

        dbContext.ChangeTracker.Clear();

        vehicle = await dbContext.Vehicles.SingleAsync(x => x.Id == vehicleId);

        Assert.AreEqual(VehicleAuditStatus.Approved, vehicle.AuditStatus);
        Assert.AreEqual(auditorUserId, vehicle.LastAuditedByUserId);
        Assert.IsNotNull(vehicle.LastAuditedAt);
        Assert.AreEqual("资料齐全", vehicle.LastAuditRemark);

        var allRecords = await dbContext.VehicleAuditRecords
            .Where(x => x.VehicleId == vehicleId)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, allRecords.Count);
        Assert.AreEqual(AuditActionType.Approved, allRecords[1].AuditAction);
        Assert.AreEqual(
            (byte)VehicleAuditStatus.Pending,
            allRecords[1].PreviousAuditStatus);
        Assert.AreEqual(
            (byte)VehicleAuditStatus.Approved,
            allRecords[1].CurrentAuditStatus);
        Assert.AreEqual(
            AuditOperatorType.PlatformAdmin,
            allRecords[1].OperatorType);
    }

    [TestMethod]
    public async Task Reject_ThenResubmit_ShouldRecordResubmittedAction()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        await SeedManualAuditAsync(dbContext);


        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            vehicleId,
            new SubmitVehicleAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, vehicleId)
            });

        dbContext.ChangeTracker.Clear();

        await service.RejectAsync(
            auditorUserId,
            vehicleId,
            new ReviewVehicleRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, vehicleId),
                AuditRemark = "车牌照片不清晰"
            });

        dbContext.ChangeTracker.Clear();

        var rejected = await dbContext.Vehicles.SingleAsync(x => x.Id == vehicleId);
        Assert.AreEqual(VehicleAuditStatus.Rejected, rejected.AuditStatus);

        // 拒绝后重新提交。
        await service.SubmitAsync(
            ownerUserId,
            vehicleId,
            new SubmitVehicleAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, vehicleId)
            });

        dbContext.ChangeTracker.Clear();

        var records = await dbContext.VehicleAuditRecords
            .Where(x => x.VehicleId == vehicleId)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(3, records.Count);
        Assert.AreEqual(AuditActionType.Rejected, records[1].AuditAction);
        Assert.AreEqual(AuditActionType.Resubmitted, records[2].AuditAction);
        Assert.AreEqual(
            (byte)VehicleAuditStatus.Rejected,
            records[2].PreviousAuditStatus);

        var vehicle = await dbContext.Vehicles.SingleAsync(x => x.Id == vehicleId);
        Assert.AreEqual(VehicleAuditStatus.Pending, vehicle.AuditStatus);
    }

    [TestMethod]
    public async Task Reject_WithoutRemark_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        await SeedManualAuditAsync(dbContext);


        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            vehicleId,
            new SubmitVehicleAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, vehicleId)
            });

        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetRowVersionAsync(dbContext, vehicleId);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.RejectAsync(
                auditorUserId,
                vehicleId,
                new ReviewVehicleRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task Submit_WhenAlreadyPending_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        await SeedManualAuditAsync(dbContext);


        var ownerUserId = await CreateUserAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            vehicleId,
            new SubmitVehicleAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, vehicleId)
            });

        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetRowVersionAsync(dbContext, vehicleId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.SubmitAsync(
                ownerUserId,
                vehicleId,
                new SubmitVehicleAuditRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task Submit_WithStaleRowVersion_ShouldThrowConcurrencyException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);

        var staleRowVersion = await GetRowVersionAsync(dbContext, vehicleId);

        // 用独立上下文改动车辆资料以抬高 RowVersion，
        // 但不改变审核状态，保证提交动作本身合法、只有版本过期。
        await using (var otherContext = testDb.CreateDbContext())
        {
            var otherVehicle = await otherContext.Vehicles
                .SingleAsync(x => x.Id == vehicleId);

            otherVehicle.UpdatedAt = DateTime.UtcNow;

            await otherContext.SaveChangesAsync();
        }

        await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(() =>
            service.SubmitAsync(
                ownerUserId,
                vehicleId,
                new SubmitVehicleAuditRequest { RowVersion = staleRowVersion }));
    }

    [TestMethod]
    public async Task Submit_ByNonOwner_ShouldThrowKeyNotFoundException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var otherUserId = await CreateUserAsync(dbContext, "他人");
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);

        var rowVersion = await GetRowVersionAsync(dbContext, vehicleId);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(() =>
            service.SubmitAsync(
                otherUserId,
                vehicleId,
                new SubmitVehicleAuditRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task GetPendingPage_ShouldOnlyReturnPendingVehicles()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        await SeedManualAuditAsync(dbContext);


        var ownerUserId = await CreateUserAsync(dbContext);
        var pendingVehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var notSubmittedVehicleId = await CreateVehicleAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            pendingVehicleId,
            new SubmitVehicleAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, pendingVehicleId)
            });

        dbContext.ChangeTracker.Clear();

        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        var page = await service.GetPendingPageAsync(auditorUserId, 1, 10);

        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(1, page.Items.Count);
        Assert.AreEqual(pendingVehicleId, page.Items[0].Id);
        Assert.AreNotEqual(
            notSubmittedVehicleId,
            page.Items[0].Id);
    }

    [TestMethod]
    public async Task GetHistory_ByNonOwner_ShouldReturnNull()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var otherUserId = await CreateUserAsync(dbContext, "他人");
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            vehicleId,
            new SubmitVehicleAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, vehicleId)
            });

        dbContext.ChangeTracker.Clear();

        Assert.IsNull(
            await service.GetHistoryAsync(otherUserId, vehicleId));

        var history = await service.GetHistoryAsync(ownerUserId, vehicleId);

        Assert.IsNotNull(history);
        Assert.AreEqual(1, history.Items.Count);
    }

    [TestMethod]
    public async Task Submit_WhenManualAuditDisabled_ShouldAutoApprove()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        // 默认状态：无配置行 → 自动审核通过。
        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);

        await service.SubmitAsync(
            ownerUserId,
            vehicleId,
            new SubmitVehicleAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, vehicleId)
            });

        dbContext.ChangeTracker.Clear();

        var vehicle = await dbContext.Vehicles.SingleAsync(x => x.Id == vehicleId);

        Assert.AreEqual(VehicleAuditStatus.Approved, vehicle.AuditStatus);
        Assert.AreEqual(VehicleAuditService.AutoApproveRemark, vehicle.LastAuditRemark);
        Assert.IsNull(vehicle.LastAuditedByUserId);
        Assert.IsNotNull(vehicle.LastAuditedAt);

        var records = await dbContext.VehicleAuditRecords
            .Where(x => x.VehicleId == vehicleId)
            .ToListAsync();

        Assert.AreEqual(1, records.Count);
        Assert.AreEqual(AuditActionType.Approved, records[0].AuditAction);
        Assert.AreEqual(
            (byte)VehicleAuditStatus.NotSubmitted,
            records[0].PreviousAuditStatus);
        Assert.AreEqual(
            (byte)VehicleAuditStatus.Approved,
            records[0].CurrentAuditStatus);
        Assert.AreEqual(VehicleAuditService.AutoApproveRemark, records[0].AuditRemark);
        Assert.AreEqual(ownerUserId, records[0].OperatorUserId);
        Assert.AreEqual(AuditOperatorType.NormalUser, records[0].OperatorType);
    }

    [TestMethod]
    public async Task Resubmit_WhenManualAuditDisabled_ShouldAutoApprove()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(
            dbContext,
            ownerUserId,
            VehicleAuditStatus.Rejected);

        await service.SubmitAsync(
            ownerUserId,
            vehicleId,
            new SubmitVehicleAuditRequest
            {
                RowVersion = await GetRowVersionAsync(dbContext, vehicleId)
            });

        dbContext.ChangeTracker.Clear();

        var vehicle = await dbContext.Vehicles.SingleAsync(x => x.Id == vehicleId);

        Assert.AreEqual(VehicleAuditStatus.Approved, vehicle.AuditStatus);
        Assert.AreEqual(VehicleAuditService.AutoApproveRemark, vehicle.LastAuditRemark);

        var records = await dbContext.VehicleAuditRecords
            .Where(x => x.VehicleId == vehicleId)
            .ToListAsync();

        Assert.AreEqual(1, records.Count);
        Assert.AreEqual(
            (byte)VehicleAuditStatus.Rejected,
            records[0].PreviousAuditStatus);
        Assert.AreEqual(
            (byte)VehicleAuditStatus.Approved,
            records[0].CurrentAuditStatus);
    }

    [TestMethod]
    public async Task GetToggleState_ShouldReflectConfiguration()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        var state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);

        await SeedManualAuditAsync(dbContext, "true");
        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsTrue(state.ManualAuditEnabled);

        var config = await dbContext.SystemConfigurations.SingleAsync();
        config.ConfigValue = "abc";
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);

        config = await dbContext.SystemConfigurations.SingleAsync();
        config.ConfigValue = "true";
        config.IsEnabled = false;
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);
    }

    [TestMethod]
    public async Task AutoApprovePending_ShouldApproveAllAndWriteAuditLog()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var otherOwnerUserId = await CreateUserAsync(dbContext, "另一车主");
        var thirdOwnerUserId = await CreateUserAsync(dbContext, "第三车主");
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        var pendingVehicleId = await CreateVehicleAsync(
            dbContext,
            ownerUserId,
            VehicleAuditStatus.Pending);
        var anotherPendingVehicleId = await CreateVehicleAsync(
            dbContext,
            otherOwnerUserId,
            VehicleAuditStatus.Pending);

        // 已注销的待审核车辆不参与自动通过。
        var cancelledVehicleId = await CreateVehicleAsync(
            dbContext,
            thirdOwnerUserId,
            VehicleAuditStatus.Pending);
        await dbContext.Vehicles
            .Where(x => x.Id == cancelledVehicleId)
            .ExecuteUpdateAsync(x => x.SetProperty(
                v => v.VehicleStatus,
                VehicleStatus.Cancelled));
        dbContext.ChangeTracker.Clear();

        var result = await service.AutoApprovePendingAsync(auditorUserId);

        Assert.AreEqual(2, result.ApprovedCount);

        dbContext.ChangeTracker.Clear();

        var approvedVehicles = await dbContext.Vehicles
            .Where(x => x.Id == pendingVehicleId
                || x.Id == anotherPendingVehicleId)
            .ToListAsync();

        Assert.IsTrue(approvedVehicles.All(
            x => x.AuditStatus == VehicleAuditStatus.Approved
            && x.LastAuditRemark == VehicleAuditService.AutoApproveRemark
            && x.LastAuditedByUserId == null));

        var records = await dbContext.VehicleAuditRecords
            .Where(x => x.VehicleId == pendingVehicleId
                || x.VehicleId == anotherPendingVehicleId)
            .ToListAsync();

        Assert.AreEqual(2, records.Count);
        Assert.IsTrue(records.All(
            x => x.AuditAction == AuditActionType.Approved
            && x.PreviousAuditStatus == (byte)VehicleAuditStatus.Pending
            && x.OperatorType == AuditOperatorType.PlatformAdmin
            && x.OperatorUserId == auditorUserId));

        var cancelledVehicle = await dbContext.Vehicles.SingleAsync(
            x => x.Id == cancelledVehicleId);

        Assert.AreEqual(VehicleAuditStatus.Pending, cancelledVehicle.AuditStatus);

        var auditLog = await dbContext.AuditLogs
            .SingleAsync(x => x.ActionCode
                == AuditLogCodes.Actions.VehicleAuditAutoApprove);

        Assert.AreEqual(AuditActionResult.Success, auditLog.ActionResult);
        Assert.AreEqual(auditorUserId, auditLog.ActorUserId);
        Assert.AreEqual(AuditLogCodes.Modules.Vehicle, auditLog.ModuleCode);
        StringAssert.Contains(auditLog.ActionSummary, "2");
    }

    [TestMethod]
    public async Task AutoApprovePending_WhenManualAuditEnabled_ShouldThrow()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        await SeedManualAuditAsync(dbContext, "true");
        var service = CreateService(dbContext);

        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.AutoApprovePendingAsync(auditorUserId));

        Assert.AreEqual(
            0,
            await dbContext.VehicleAuditRecords.CountAsync());
    }

    [TestMethod]
    public async Task AutoApprovePending_WithoutPermission_ShouldDenyAndWriteFailureAudit()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var normalUserId = await CreateUserAsync(dbContext, "普通用户");
        var ownerUserId = await CreateUserAsync(dbContext, "车主");
        await CreateVehicleAsync(
            dbContext,
            ownerUserId,
            VehicleAuditStatus.Pending);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.AutoApprovePendingAsync(normalUserId));

        var auditLog = await dbContext.AuditLogs
            .SingleAsync(x => x.ActionCode
                == AuditLogCodes.Actions.AccessDenied);

        Assert.AreEqual(AuditActionResult.Failure, auditLog.ActionResult);
        Assert.AreEqual(normalUserId, auditLog.ActorUserId);
        Assert.AreEqual(AuditLogCodes.Modules.Vehicle, auditLog.ModuleCode);
        StringAssert.Contains(auditLog.ActionSummary, "VEHICLE_AUDIT");

        var pendingCount = await dbContext.Vehicles
            .CountAsync(x => x.AuditStatus == VehicleAuditStatus.Pending);
        Assert.AreEqual(1, pendingCount);
    }
}
