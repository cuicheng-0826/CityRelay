using CityRelay.Application.Vehicles;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Vehicles;

public sealed class DriverVehicleAuthorizationService
    : IDriverVehicleAuthorizationService
{
    private readonly CityRelayDbContext _dbContext;

    public DriverVehicleAuthorizationService(
        CityRelayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<long> GrantAsync(
        long driverId,
        long vehicleId,
        byte authorizationType,
        long authorizedByUserId,
        DateTime startAt,
        DateTime? endAt,
        CancellationToken cancellationToken = default)
    {
        if (driverId <= 0 || vehicleId <= 0)
            throw new ArgumentException("司机或车辆 ID 无效。");

        if (authorizationType is not (1 or 2))
            throw new ArgumentException("授权类型无效。");

        if (startAt.Kind != DateTimeKind.Utc ||
            (endAt.HasValue &&
             endAt.Value.Kind != DateTimeKind.Utc))
        {
            throw new ArgumentException(
                "授权时间必须使用 UTC 时间。");
        }

        if (endAt.HasValue && endAt.Value <= startAt)
            throw new ArgumentException("授权结束时间必须晚于开始时间。");

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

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
                x.AuditStatus
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (driver is null)
            throw new InvalidOperationException("司机档案不存在。");

        if (driver.DriverStatus != 1 || driver.AuditStatus != 3)
            throw new InvalidOperationException(
                "司机未处于正常且审核通过状态。");

        var vehicle = await _dbContext.Vehicles
            .AsNoTracking()
            .Where(x => x.Id == vehicleId)
            .Select(x => new
            {
                x.Id,
                x.OwnerUserId,
                x.IsCancelled,
                x.AuditStatus
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (vehicle is null)
            throw new InvalidOperationException("车辆不存在。");

        if (vehicle.IsCancelled)
            throw new InvalidOperationException("车辆已经注销。");

        if (vehicle.AuditStatus != VehicleAuditStatus.Approved)
            throw new InvalidOperationException("车辆尚未审核通过。");

        var operatorUser = await _dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == authorizedByUserId)
            .Select(x => new
            {
                x.Id,
                x.AccountStatus
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (operatorUser is null || operatorUser.AccountStatus != 1)
            throw new InvalidOperationException(
                "授权操作人不存在或账户不可用。");

        if (authorizationType == 1)
        {
            // 本人车辆使用：司机本人必须就是车辆所有人。
            if (driver.UserId != vehicle.OwnerUserId)
                throw new InvalidOperationException(
                    "本人车辆使用要求司机与车辆所有人为同一用户。");

            if (authorizedByUserId != driver.UserId)
                throw new InvalidOperationException(
                    "本人车辆授权必须由司机本人操作。");
        }
        else
        {
            // 车主授权使用：授权确认必须由车辆所有人操作。
            if (authorizedByUserId != vehicle.OwnerUserId)
                throw new InvalidOperationException(
                    "他人车辆授权必须由车辆所有人确认。");
        }

        var hasOverlap = await _dbContext.DriverVehicles
            .AnyAsync(x =>
                x.DriverId == driverId &&
                x.VehicleId == vehicleId &&
                x.AuthorizationStatus ==
                    DriverVehicleAuthorizationStatus.Active &&
                x.StartAt < (endAt ?? DateTime.MaxValue) &&
                (x.EndAt == null || x.EndAt > startAt),
                cancellationToken);

        if (hasOverlap)
            throw new InvalidOperationException(
                "该司机与车辆在指定时间范围内已经存在有效授权。");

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
            AuthorizedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.DriverVehicles.Add(authorization);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return authorization.Id;
    }

    public async Task RevokeAsync(
        long driverVehicleId,
        long operatorUserId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

        var authorization = await _dbContext.DriverVehicles
            .Include(x => x.Driver)
            .Include(x => x.Vehicle)
            .SingleOrDefaultAsync(
                x => x.Id == driverVehicleId,
                cancellationToken);

        if (authorization is null)
            throw new InvalidOperationException("授权记录不存在。");

        await AcquireAuthorizationLockAsync(
            authorization.DriverId,
            authorization.VehicleId,
            cancellationToken);

        if (authorization.AuthorizationStatus !=
            DriverVehicleAuthorizationStatus.Active)
        {
            throw new InvalidOperationException(
                "只有有效授权才能撤销。");
        }

        var isDriver =
            authorization.Driver.UserId == operatorUserId;

        var isOwner =
            authorization.Vehicle.OwnerUserId == operatorUserId;

        if (!isDriver && !isOwner)
            throw new InvalidOperationException(
                "只有司机本人或车辆所有人可以撤销授权。");

        if (reason?.Length > 500)
            throw new ArgumentException("撤销原因不能超过 500 个字符。");

        var now = DateTime.UtcNow;

        authorization.AuthorizationStatus =
            DriverVehicleAuthorizationStatus.Revoked;

        authorization.RevokedByUserId = operatorUserId;
        authorization.RevokedAt = now;
        authorization.RevocationReason = reason;
        authorization.UpdatedAt = now;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task AcquireAuthorizationLockAsync(
        long driverId,
        long vehicleId,
        CancellationToken cancellationToken)
    {
        var resource = $"DriverVehicle:{driverId}:{vehicleId}";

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