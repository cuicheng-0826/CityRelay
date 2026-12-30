
using CityRelay.Application.Vehicles;
using CityRelay.Application.Vehicles.Models;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Vehicles;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Vehicles;

[TestClass]
[DoNotParallelize]
public class VehicleManagementServiceTests
{
    private static SqlServerTestDatabase? _database;

    [ClassInitialize]
    public static async Task ClassInitialize(TestContext context)
    {
        if (SqlServerTestDatabase.IsConfigured)
        {
            _database = await SqlServerTestDatabase.CreateAsync();
        }
    }

    [ClassCleanup]
    public static async Task ClassCleanup()
    {
        if (_database is not null)
        {
            await _database.DisposeAsync();
            _database = null;
        }
    }

    // =========================================================
    // 新增车辆
    // =========================================================

    [TestMethod]
    public async Task CreateAsync_WithValidRequest_ShouldCreateVehicle()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        var vehicleId = await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "京A12346",
                VehicleType = VehicleType.Flatbed,
                VehicleLength = 9.6m,
                LoadWeight = 20m
            });

        var vehicle = await db.Vehicles
            .AsNoTracking()
            .SingleAsync(x => x.Id == vehicleId);

        Assert.IsTrue(vehicleId > 0);
        Assert.AreEqual(ownerUserId, vehicle.OwnerUserId);
        Assert.AreEqual("京A12346", vehicle.PlateNumber);
        Assert.AreEqual("京A12346", vehicle.PlateNumberNormalized);
        Assert.AreEqual(VehicleType.Flatbed, vehicle.VehicleType);
        Assert.AreEqual(9.6m, vehicle.VehicleLength);
        Assert.AreEqual(20m, vehicle.LoadWeight);
        Assert.AreEqual(VehicleStatus.Normal, vehicle.VehicleStatus);
        Assert.AreEqual(
            VehicleAuditStatus.NotSubmitted,
            vehicle.AuditStatus);
    }

    [TestMethod]
    public async Task CreateAsync_WithInactiveUser_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db, userStatus: UserStatus.Disabled);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateAsync(
                ownerUserId,
                new CreateVehicleRequest
                {
                    PlateNumber = "沪A12345",
                    VehicleType = VehicleType.Van
                }));
    }

    [TestMethod]
    public async Task CreateAsync_WithEmptyPlateNumber_ShouldThrowArgumentException()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => service.CreateAsync(
                ownerUserId,
                new CreateVehicleRequest
                {
                    PlateNumber = " ",
                    VehicleType = VehicleType.Flatbed
                }));
    }

    [TestMethod]
    public async Task CreateAsync_WithInvalidVehicleType_ShouldThrowArgumentOutOfRangeException()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.CreateAsync(
                ownerUserId,
                new CreateVehicleRequest
                {
                    PlateNumber = "粤A12345",
                    VehicleType = (VehicleType)99
                }));
    }

    [TestMethod]
    public async Task CreateAsync_WithNonPositiveVehicleLength_ShouldThrowArgumentOutOfRangeException()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.CreateAsync(
                ownerUserId,
                new CreateVehicleRequest
                {
                    PlateNumber = "粤A12346",
                    VehicleType = VehicleType.Flatbed,
                    VehicleLength = 0
                }));
    }

    [TestMethod]
    public async Task CreateAsync_WithNonPositiveLoadWeight_ShouldThrowArgumentOutOfRangeException()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.CreateAsync(
                ownerUserId,
                new CreateVehicleRequest
                {
                    PlateNumber = "粤A12347",
                    VehicleType = VehicleType.Flatbed,
                    LoadWeight = -1m
                }));
    }

    [TestMethod]
    public async Task CreateAsync_WithDuplicateNormalizedPlateNumber_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();

        var firstOwnerId = await CreateUserAsync(db);
        var secondOwnerId = await CreateUserAsync(db);

        var service = CreateService(db);

        await service.CreateAsync(
            firstOwnerId,
            new CreateVehicleRequest
            {
                PlateNumber = "京A12345",
                VehicleType = VehicleType.Flatbed
            });

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.CreateAsync(
                secondOwnerId,
                new CreateVehicleRequest
                {
                    // 空格和大小写规范化后与第一辆车相同。
                    PlateNumber = " 京a12345 ",
                    VehicleType = VehicleType.Van
                }));
    }

    // =========================================================
    // 修改车辆
    // =========================================================

    [TestMethod]
    public async Task UpdateAsync_WithValidRequest_ShouldUpdateVehicle()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        var vehicleId = await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "浙A12345",
                VehicleType = VehicleType.Flatbed
            });

        var original = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(original);

        await service.UpdateAsync(
            ownerUserId,
            vehicleId,
            new UpdateVehicleRequest
            {
                PlateNumber = "浙A54321",
                VehicleType = VehicleType.Van,
                VehicleLength = 7.6m,
                LoadWeight = 15m,
                RowVersion = original.RowVersion
            });

        var updated = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(updated);
        Assert.AreEqual("浙A54321", updated.PlateNumber);
        Assert.AreEqual("浙A54321",
            await db.Vehicles
                .Where(x => x.Id == vehicleId)
                .Select(x => x.PlateNumberNormalized)
                .SingleAsync());

        Assert.AreEqual(VehicleType.Van, updated.VehicleType);
        Assert.AreEqual(7.6m, updated.VehicleLength);
        Assert.AreEqual(15m, updated.LoadWeight);
    }

    [TestMethod]
    public async Task UpdateAsync_ByOtherUser_ShouldThrowKeyNotFoundException()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var otherUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        var vehicleId = await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "苏A12345",
                VehicleType = VehicleType.Flatbed
            });

        var original = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(original);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(
            () => service.UpdateAsync(
                otherUserId,
                vehicleId,
                new UpdateVehicleRequest
                {
                    PlateNumber = "苏A54321",
                    VehicleType = VehicleType.Van,
                    RowVersion = original.RowVersion
                }));
    }

    [TestMethod]
    public async Task UpdateAsync_WhenVehicleIsCancelled_ShouldThrowInvalidOperationException()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        var vehicleId = await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "鲁A12345",
                VehicleType = VehicleType.Flatbed
            });

        var original = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(original);

        await service.ChangeStatusAsync(
            ownerUserId,
            vehicleId,
            VehicleStatus.Cancelled,
            original.RowVersion);

        var cancelled = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(cancelled);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.UpdateAsync(
                ownerUserId,
                vehicleId,
                new UpdateVehicleRequest
                {
                    PlateNumber = "鲁A54321",
                    VehicleType = VehicleType.Van,
                    RowVersion = cancelled.RowVersion
                }));
    }

    [TestMethod]
    public async Task UpdateAsync_WithStaleRowVersion_ShouldThrowDbUpdateConcurrencyException()
    {
        long ownerUserId;
        long vehicleId;
        byte[] originalRowVersion;

        // 第一阶段：创建用户和车辆，获取初始 RowVersion。
        await using (var setupDb = CreateDbContext())
        {
            ownerUserId = await CreateUserAsync(setupDb);

            var setupService = CreateService(setupDb);

            vehicleId = await setupService.CreateAsync(
                ownerUserId,
                new CreateVehicleRequest
                {
                    PlateNumber = "皖A12345",
                    VehicleType = VehicleType.Flatbed
                });

            var original = await setupService.GetByIdAsync(
                ownerUserId,
                vehicleId);

            Assert.IsNotNull(original);

            originalRowVersion = original.RowVersion.ToArray();
        }

        // 第二阶段：模拟其他请求修改车辆。
        await using (var anotherDb = CreateDbContext())
        {
            var vehicle = await anotherDb.Vehicles
                .SingleAsync(x => x.Id == vehicleId);

            vehicle.LoadWeight = 30m;

            await anotherDb.SaveChangesAsync();
        }

        // 第三阶段：使用旧 RowVersion 提交修改。
        await using (var requestDb = CreateDbContext())
        {
            var service = CreateService(requestDb);

            await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(
                () => service.UpdateAsync(
                    ownerUserId,
                    vehicleId,
                    new UpdateVehicleRequest
                    {
                        PlateNumber = "皖A54321",
                        VehicleType = VehicleType.Van,
                        RowVersion = originalRowVersion
                    }));
        }
    }

    [TestMethod]
    public async Task UpdateAsync_ShouldResetAuditStatusToNotSubmitted()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        var vehicleId = await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "闽A12345",
                VehicleType = VehicleType.Flatbed
            });

        // 模拟车辆已经审核通过。
        var vehicle = await db.Vehicles
            .SingleAsync(x => x.Id == vehicleId);

        vehicle.AuditStatus = VehicleAuditStatus.Approved;
        vehicle.LastAuditRemark = "审核通过";

        await db.SaveChangesAsync();

        // 获取最新 RowVersion。
        var anotherService = CreateService(db);
        var original = await anotherService.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(original);

        await anotherService.UpdateAsync(
            ownerUserId,
            vehicleId,
            new UpdateVehicleRequest
            {
                PlateNumber = "闽A54321",
                VehicleType = VehicleType.Van,
                RowVersion = original.RowVersion
            });

        var updated = await db.Vehicles
            .AsNoTracking()
            .SingleAsync(x => x.Id == vehicleId);

        Assert.AreEqual(
            VehicleAuditStatus.NotSubmitted,
            updated.AuditStatus);

        Assert.IsNull(updated.LastAuditRemark);
        Assert.IsNull(updated.LastAuditedByUserId);
        Assert.IsNull(updated.LastAuditedAt);
    }

    // =========================================================
    // 查询车辆
    // =========================================================

    [TestMethod]
    public async Task GetByIdAsync_ByOwner_ShouldReturnVehicle()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        var vehicleId = await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "赣A12345",
                VehicleType = VehicleType.Van
            });

        var result = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(result);
        Assert.AreEqual(vehicleId, result.Id);
        Assert.AreEqual(ownerUserId, result.OwnerUserId);
    }

    [TestMethod]
    public async Task GetByIdAsync_ByOtherUser_ShouldReturnNull()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var otherUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        var vehicleId = await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "赣A54321",
                VehicleType = VehicleType.Van
            });

        var result = await service.GetByIdAsync(
            otherUserId,
            vehicleId);

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task GetPageAsync_ShouldReturnOnlyOwnerVehicles()
    {
        await using var db = CreateDbContext();

        var ownerUserId = await CreateUserAsync(db);
        var otherUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "粤B10001",
                VehicleType = VehicleType.Flatbed
            });

        await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "粤B10002",
                VehicleType = VehicleType.Van
            });

        await service.CreateAsync(
            otherUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "粤B10003",
                VehicleType = VehicleType.Fence
            });

        var result = await service.GetPageAsync(
            ownerUserId,
            pageNumber: 1,
            pageSize: 10);

        Assert.AreEqual(2, result.TotalCount);
        Assert.AreEqual(2, result.Items.Count);
        Assert.IsTrue(
            result.Items.All(x => x.OwnerUserId == ownerUserId));
    }

    [TestMethod]
    public async Task GetPageAsync_WithInvalidPageSize_ShouldThrowArgumentOutOfRangeException()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(
            () => service.GetPageAsync(
                ownerUserId,
                pageNumber: 1,
                pageSize: 101));
    }

    // =========================================================
    // 车辆状态
    // =========================================================

    [TestMethod]
    public async Task ChangeStatusAsync_ToDisabled_ShouldUpdateVehicleStatus()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        var vehicleId = await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "湘A12345",
                VehicleType = VehicleType.Flatbed
            });

        var original = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(original);

        await service.ChangeStatusAsync(
            ownerUserId,
            vehicleId,
            VehicleStatus.Disabled,
            original.RowVersion);

        var updated = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(updated);
        Assert.AreEqual(
            VehicleStatus.Disabled,
            updated.VehicleStatus);
    }

    [TestMethod]
    public async Task ChangeStatusAsync_ToCancelled_ShouldUpdateVehicleStatus()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        var vehicleId = await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "湘A54321",
                VehicleType = VehicleType.Flatbed
            });

        var original = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(original);

        await service.ChangeStatusAsync(
            ownerUserId,
            vehicleId,
            VehicleStatus.Cancelled,
            original.RowVersion);

        var updated = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(updated);
        Assert.AreEqual(
            VehicleStatus.Cancelled,
            updated.VehicleStatus);
    }

    [TestMethod]
    public async Task ChangeStatusAsync_WhenVehicleIsCancelled_ShouldNotRestoreVehicle()
    {
        await using var db = CreateDbContext();
        var ownerUserId = await CreateUserAsync(db);

        var service = CreateService(db);

        var vehicleId = await service.CreateAsync(
            ownerUserId,
            new CreateVehicleRequest
            {
                PlateNumber = "湘A54322",
                VehicleType = VehicleType.Flatbed
            });

        var original = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(original);

        await service.ChangeStatusAsync(
            ownerUserId,
            vehicleId,
            VehicleStatus.Cancelled,
            original.RowVersion);

        var cancelled = await service.GetByIdAsync(
            ownerUserId,
            vehicleId);

        Assert.IsNotNull(cancelled);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.ChangeStatusAsync(
                ownerUserId,
                vehicleId,
                VehicleStatus.Normal,
                cancelled.RowVersion));
    }

    // =========================================================
    // 测试辅助方法
    // =========================================================

    private static CityRelayDbContext CreateDbContext()
    {
        return GetDatabase().CreateDbContext();
    }

    private static VehicleManagementService CreateService(
        CityRelayDbContext dbContext)
    {
        return new VehicleManagementService(dbContext);
    }

    private static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        UserStatus userStatus = UserStatus.Normal)
    {
        var connection = dbContext.Database.GetDbConnection();
        var now = DateTime.UtcNow;

        var user = new User
        {
            UserNo = Guid.NewGuid().ToString("N"),
            Nickname = "车辆测试用户",
            UserStatus = userStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Users.Add(user);

        await dbContext.SaveChangesAsync();

        return user.Id;
    }

    private static SqlServerTestDatabase GetDatabase()
    {
        if (_database is null)
        {
            Assert.Inconclusive(
                "未启用 SQL Server 集成测试。" +
                "请配置 CITYRELAY_TEST_SQLSERVER，" +
                "并设置 CITYRELAY_ALLOW_TEST_DATABASE_CREATION=1。");
        }

        return _database!;
    }
}
