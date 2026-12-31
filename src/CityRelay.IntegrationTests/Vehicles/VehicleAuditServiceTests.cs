using CityRelay.Application.Vehicles.Models;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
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
            RbacTestHelper.CreateAuditWriter(dbContext));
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
        long ownerUserId)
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
            AuditStatus = VehicleAuditStatus.NotSubmitted,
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
}
