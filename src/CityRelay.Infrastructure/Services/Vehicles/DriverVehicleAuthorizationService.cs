
using CityRelay.Application.Vehicles;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace CityRelay.Infrastructure.Services.Vehicles;

/// <summary>
/// 司机车辆授权服务。
/// </summary>
public sealed class DriverVehicleAuthorizationService
    : IDriverVehicleAuthorizationService
{
    private readonly CityRelayDbContext _dbContext;

    public DriverVehicleAuthorizationService(
        CityRelayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// 创建司机车辆授权。
    /// </summary>
    public async Task<long> GrantAsync(
        long driverId,
        long vehicleId,
        DriverVehicleAuthorizationType authorizationType,
        long authorizedByUserId,
        DateTime startAt,
        DateTime? endAt,
        CancellationToken cancellationToken = default)
    {
        if (driverId <= 0)
            throw new ArgumentException("司机 ID 无效。", nameof(driverId));

        if (vehicleId <= 0)
            throw new ArgumentException("车辆 ID 无效。", nameof(vehicleId));

        if (authorizedByUserId <= 0)
            throw new ArgumentException(
                "授权操作人 ID 无效。",
                nameof(authorizedByUserId));

        if (!Enum.IsDefined(authorizationType))
            throw new ArgumentException("授权类型无效。", nameof(authorizationType));

        DriverVehicleAuthorizationPeriodRules.ValidateRange(
            startAt,
            endAt);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // 所有授权写入操作必须先获取相同组合的应用锁。
        await AcquireAuthorizationLockAsync(
            driverId,
            vehicleId,
            cancellationToken);

        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.Id == driverId)
            .Select(x => new
            {
                x.Id,
                x.UserId,
                x.DriverStatus,
                x.AuditStatus,
                UserStatus = x.User.UserStatus
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (driver is null)
            throw new InvalidOperationException("司机档案不存在。");

        if (driver.UserStatus != UserStatus.Normal)
            throw new InvalidOperationException("司机账户不可用。");

        if (driver.DriverStatus != DriverStatus.Normal ||
            driver.AuditStatus != DriverAuditStatus.Approved)
        {
            throw new InvalidOperationException(
                "司机未处于正常且审核通过状态。");
        }

        var vehicle = await _dbContext.Vehicles
            .AsNoTracking()
            .Where(x => x.Id == vehicleId)
            .Select(x => new
            {
                x.Id,
                x.OwnerUserId,
                x.VehicleStatus,
                x.AuditStatus
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (vehicle is null)
            throw new InvalidOperationException("车辆不存在。");

        if (vehicle.VehicleStatus == VehicleStatus.Cancelled)
            throw new InvalidOperationException("车辆已经注销。");

        if (vehicle.VehicleStatus != VehicleStatus.Normal)
            throw new InvalidOperationException("车辆当前状态不可用。");

        if (vehicle.AuditStatus != VehicleAuditStatus.Approved)
            throw new InvalidOperationException("车辆尚未审核通过。");

        var operatorUser = await _dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == authorizedByUserId)
            .Select(x => new
            {
                x.Id,
                x.UserStatus
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (operatorUser is null || operatorUser.UserStatus != UserStatus.Normal)
        {
            throw new InvalidOperationException(
                "授权操作人不存在或账户不可用。");
        }

        if (authorizationType == DriverVehicleAuthorizationType.SelfOwned)
        {
            // 本人车辆使用：
            // 司机本人必须就是车辆所有人。
            if (driver.UserId != vehicle.OwnerUserId)
            {
                throw new InvalidOperationException(
                    "本人车辆使用要求司机与车辆所有人为同一用户。");
            }

            if (authorizedByUserId != driver.UserId)
            {
                throw new InvalidOperationException(
                    "本人车辆授权必须由司机本人操作。");
            }
        }
        else
        {
            // 车主授权使用：
            // 授权确认必须由车辆所有人操作。
            if (authorizedByUserId != vehicle.OwnerUserId)
            {
                throw new InvalidOperationException(
                    "他人车辆授权必须由车辆所有人确认。");
            }
        }

        // 半开区间 [StartAt, EndAt)：
        // Existing.StartAt < New.EndAt
        // AND Existing.EndAt > New.StartAt
        //
        // 任一 EndAt 为空表示没有预设结束时间。
        var hasOverlap = await _dbContext.DriverVehicles
            .AnyAsync(
                x =>
                    x.DriverId == driverId &&
                    x.VehicleId == vehicleId &&
                    x.AuthorizationStatus ==
                        DriverVehicleAuthorizationStatus.Active &&
                    (!endAt.HasValue ||
                     x.StartAt < endAt.Value) &&
                    (!x.EndAt.HasValue ||
                     x.EndAt > startAt),
                cancellationToken);

        if (hasOverlap)
        {
            throw new InvalidOperationException(
                "该司机与车辆在指定时间范围内已经存在有效授权。");
        }

        var now = DateTime.UtcNow;

        var authorization = new DriverVehicle
        {
            DriverId = driverId,
            VehicleId = vehicleId,
            AuthorizationType = authorizationType,
            AuthorizationStatus =
                DriverVehicleAuthorizationStatus.Active,
            StartAt = startAt,
            EndAt = endAt,
            AuthorizedByUserId = authorizedByUserId,
            CreatedAt = now
        };

        _dbContext.DriverVehicles.Add(authorization);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return authorization.Id;
    }

    /// <summary>
    /// 撤销司机车辆授权。
    /// </summary>
    public async Task RevokeAsync(
        long driverVehicleId,
        long operatorUserId,
        CancellationToken cancellationToken = default)
    {
        if (driverVehicleId <= 0)
        {
            throw new ArgumentException(
                "授权记录 ID 无效。",
                nameof(driverVehicleId));
        }

        if (operatorUserId <= 0)
        {
            throw new ArgumentException(
                "操作人 ID 无效。",
                nameof(operatorUserId));
        }

        // 第一步：事务外仅读取锁定组合。
        // 不在此处持有授权记录的事务锁。
        var target = await _dbContext.DriverVehicles
            .AsNoTracking()
            .Where(x => x.Id == driverVehicleId)
            .Select(x => new
            {
                x.DriverId,
                x.VehicleId
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (target is null)
            throw new InvalidOperationException("授权记录不存在。");

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // 第二步：先获取与 GrantAsync 相同的组合锁。
        await AcquireAuthorizationLockAsync(
            target.DriverId,
            target.VehicleId,
            cancellationToken);

        // 第三步：获取锁后重新读取授权记录。
        // 不使用事务外读取的授权状态。
        var authorization = await _dbContext.DriverVehicles
            .Include(x => x.Driver)
            .Include(x => x.Vehicle)
            .SingleOrDefaultAsync(
                x => x.Id == driverVehicleId,
                cancellationToken);

        if (authorization is null)
            throw new InvalidOperationException("授权记录不存在。");

        if (authorization.AuthorizationStatus !=
            DriverVehicleAuthorizationStatus.Active)
        {
            throw new InvalidOperationException(
                "只有有效授权才能撤销。");
        }

        // 第四步：验证操作者账户状态。
        var operatorUser = await _dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == operatorUserId)
            .Select(x => new
            {
                x.Id,
                x.UserStatus
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (operatorUser is null || operatorUser.UserStatus != UserStatus.Normal)
        {
            throw new InvalidOperationException(
                "操作人不存在或账户不可用。");
        }

        var isDriver =
            authorization.Driver.UserId == operatorUserId;

        var isOwner =
            authorization.Vehicle.OwnerUserId == operatorUserId;

        if (!isDriver && !isOwner)
        {
            throw new InvalidOperationException(
                "只有司机本人或车辆所有人可以撤销授权。");
        }

        // 第五步：修改授权状态。
        var now = DateTime.UtcNow;

        authorization.AuthorizationStatus =
            DriverVehicleAuthorizationStatus.Revoked;

        authorization.RevokedByUserId = operatorUserId;
        authorization.RevokedAt = now;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// 判断指定司机与车辆之间是否存在有效授权。
    /// </summary>
    public async Task<bool> HasActiveAuthorizationAsync(
        long driverId,
        long vehicleId,
        DateTime? at = null,
        CancellationToken cancellationToken = default)
    {
        if (driverId <= 0 || vehicleId <= 0)
        {
            return false;
        }

        var moment = at ?? DateTime.UtcNow;

        // 半开区间 [StartAt, EndAt)：
        // StartAt <= moment AND (EndAt 为空 OR EndAt > moment)。
        return await _dbContext.DriverVehicles
            .AsNoTracking()
            .AnyAsync(
                x =>
                    x.DriverId == driverId &&
                    x.VehicleId == vehicleId &&
                    x.AuthorizationStatus ==
                        DriverVehicleAuthorizationStatus.Active &&
                    x.StartAt <= moment &&
                    (!x.EndAt.HasValue || x.EndAt.Value > moment),
                cancellationToken);
    }

    /// <summary>
    /// 获取指定司机与车辆组合的事务级应用锁。
    /// </summary>
    private async Task AcquireAuthorizationLockAsync(
        long driverId,
        long vehicleId,
        CancellationToken cancellationToken)
    {
        var resource =
            $"DriverVehicle:{driverId}:{vehicleId}";

        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
             DECLARE @result int;

             EXEC @result = sys.sp_getapplock
                 @Resource = {resource},
                 @LockMode = 'Exclusive',
                 @LockOwner = 'Transaction',
                 @LockTimeout = 15000;

             IF @result < 0
                 THROW 51000,
                     'Unable to acquire driver vehicle authorization lock.',
                     1;
             """,
            cancellationToken);
    }
}
