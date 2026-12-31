using CityRelay.Application.Vehicles;
using CityRelay.Application.Vehicles.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Vehicles;

public sealed class VehicleManagementService : IVehicleManagementService
{
    private readonly CityRelayDbContext _dbContext;

    public VehicleManagementService(CityRelayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<long> CreateAsync(
        long ownerUserId,
        CreateVehicleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureActiveUserAsync(ownerUserId, cancellationToken);

        ValidateVehicleInformation(
            request.PlateNumber,
            request.VehicleType,
            request.VehicleLength,
            request.LoadWeight);

        var normalizedPlate = NormalizePlateNumber(request.PlateNumber);

        await EnsurePlateAvailableAsync(
            normalizedPlate,
            null,
            cancellationToken);

        var now = DateTime.UtcNow;

        var vehicle = new Vehicle
        {
            VehicleNo = Guid.NewGuid().ToString("N"),
            OwnerUserId = ownerUserId,
            PlateNumber = request.PlateNumber.Trim(),
            PlateNumberNormalized = normalizedPlate,
            VehicleType = request.VehicleType,
            VehicleLength = request.VehicleLength,
            LoadWeight = request.LoadWeight,
            VehicleStatus = VehicleStatus.Normal,
            AuditStatus = VehicleAuditStatus.NotSubmitted,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Vehicles.Add(vehicle);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return vehicle.Id;
    }

    public async Task UpdateAsync(
        long ownerUserId,
        long vehicleId,
        UpdateVehicleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateVehicleInformation(
            request.PlateNumber,
            request.VehicleType,
            request.VehicleLength,
            request.LoadWeight);

        if (request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        var vehicle = await _dbContext.Vehicles
            .SingleOrDefaultAsync(
                x => x.Id == vehicleId && x.OwnerUserId == ownerUserId,
                cancellationToken);

        if (vehicle is null)
        {
            throw new KeyNotFoundException("车辆不存在或无权操作。");
        }

        if (vehicle.VehicleStatus == VehicleStatus.Cancelled)
        {
            throw new InvalidOperationException("已注销车辆不能修改。");
        }

        var normalizedPlate = NormalizePlateNumber(request.PlateNumber);

        await EnsurePlateAvailableAsync(
            normalizedPlate,
            vehicleId,
            cancellationToken);

        // 将客户端读取到的版本作为并发检查基准。
        _dbContext.Entry(vehicle)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        vehicle.PlateNumber = request.PlateNumber.Trim();
        vehicle.PlateNumberNormalized = normalizedPlate;
        vehicle.VehicleType = request.VehicleType;
        vehicle.VehicleLength = request.VehicleLength;
        vehicle.LoadWeight = request.LoadWeight;

        // 车辆资料发生变更，需要重新提交审核。
        vehicle.AuditStatus = VehicleAuditStatus.NotSubmitted;
        vehicle.LastAuditRemark = null;
        vehicle.LastAuditedByUserId = null;
        vehicle.LastAuditedAt = null;
        vehicle.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<VehicleDto?> GetByIdAsync(
        long ownerUserId,
        long vehicleId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Vehicles
            .AsNoTracking()
            .Where(x =>
                x.Id == vehicleId &&
                x.OwnerUserId == ownerUserId)
            .Select(x => new VehicleDto
            {
                Id = x.Id,
                VehicleNo = x.VehicleNo,
                OwnerUserId = x.OwnerUserId,
                PlateNumber = x.PlateNumber,
                VehicleType = x.VehicleType,
                VehicleLength = x.VehicleLength,
                LoadWeight = x.LoadWeight,
                VehicleStatus = x.VehicleStatus,
                AuditStatus = x.AuditStatus,
                LastAuditRemark = x.LastAuditRemark,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                RowVersion = x.RowVersion
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<VehiclePageDto> GetPageAsync(
        long ownerUserId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageNumber));
        }

        if (pageSize < 1 || pageSize > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                "每页数量必须在 1 到 100 之间。");
        }

        var query = _dbContext.Vehicles
            .AsNoTracking()
            .Where(x => x.OwnerUserId == ownerUserId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new VehicleDto
            {
                Id = x.Id,
                VehicleNo = x.VehicleNo,
                OwnerUserId = x.OwnerUserId,
                PlateNumber = x.PlateNumber,
                VehicleType = x.VehicleType,
                VehicleLength = x.VehicleLength,
                LoadWeight = x.LoadWeight,
                VehicleStatus = x.VehicleStatus,
                AuditStatus = x.AuditStatus,
                LastAuditRemark = x.LastAuditRemark,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                RowVersion = x.RowVersion
            })
            .ToListAsync(cancellationToken);

        return new VehiclePageDto
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task ChangeStatusAsync(
        long ownerUserId,
        long vehicleId,
        VehicleStatus targetStatus,
        byte[] rowVersion,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(targetStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(targetStatus));
        }

        if (rowVersion is null || rowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        var vehicle = await _dbContext.Vehicles
            .SingleOrDefaultAsync(
                x => x.Id == vehicleId && x.OwnerUserId == ownerUserId,
                cancellationToken);

        if (vehicle is null)
        {
            throw new KeyNotFoundException("车辆不存在或无权操作。");
        }

        var currentStatus = vehicle.VehicleStatus;

        if (currentStatus == VehicleStatus.Cancelled)
        {
            throw new InvalidOperationException("已注销车辆不能再次变更状态。");
        }

        if (currentStatus == targetStatus)
        {
            return;
        }

        if (targetStatus is VehicleStatus.Disabled or VehicleStatus.Cancelled)
        {
            var now = DateTime.UtcNow;

            var hasUnfinishedAuthorization =
                await _dbContext.DriverVehicles.AnyAsync(
                    x =>
                        x.VehicleId == vehicleId &&
                        x.AuthorizationStatus ==
                            DriverVehicleAuthorizationStatus.Active &&
                        (!x.EndAt.HasValue || x.EndAt > now),
                    cancellationToken);

            if (hasUnfinishedAuthorization)
            {
                throw new InvalidOperationException(
                    "车辆存在尚未结束的司机授权，不能禁用或注销。");
            }
        }

        _dbContext.Entry(vehicle)
            .Property(x => x.RowVersion)
            .OriginalValue = rowVersion;

        vehicle.VehicleStatus = targetStatus;
        vehicle.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureActiveUserAsync(
        long userId,
        CancellationToken cancellationToken)
    {
        var isActive = await _dbContext.Users.AnyAsync(
            x => x.Id == userId && x.UserStatus == UserStatus.Normal,
            cancellationToken);

        if (!isActive)
        {
            throw new InvalidOperationException("用户不存在或已被禁用。");
        }
    }

    private async Task EnsurePlateAvailableAsync(
        string normalizedPlate,
        long? excludedVehicleId,
        CancellationToken cancellationToken)
    {
        var exists = await _dbContext.Vehicles.AnyAsync(
            x =>
                x.PlateNumberNormalized == normalizedPlate &&
                x.VehicleStatus != VehicleStatus.Cancelled &&
                (!excludedVehicleId.HasValue ||
                 x.Id != excludedVehicleId.Value),
            cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException("该车牌号已被其他有效车辆使用。");
        }
    }

    private static string NormalizePlateNumber(string plateNumber)
    {
        return string.Concat(
                plateNumber.Where(c => !char.IsWhiteSpace(c)))
            .ToUpperInvariant();
    }

    private static void ValidateVehicleInformation(
        string plateNumber,
        VehicleType vehicleType,
        decimal? vehicleLength,
        decimal? loadWeight)
    {
        if (string.IsNullOrWhiteSpace(plateNumber))
        {
            throw new ArgumentException("车牌号不能为空。");
        }

        var normalizedPlate = NormalizePlateNumber(plateNumber);

        if (normalizedPlate.Length > 20)
        {
            throw new ArgumentException("车牌号长度不能超过 20 个字符。");
        }

        if (!Enum.IsDefined(vehicleType) ||
            (int)vehicleType < DomainValidationLimits.MinimumVehicleTypeCode ||
            (int)vehicleType > DomainValidationLimits.MaximumVehicleTypeCode)
        {
            throw new ArgumentOutOfRangeException(nameof(vehicleType));
        }

        if (vehicleLength.HasValue && vehicleLength <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(vehicleLength),
                "车长必须大于 0。");
        }

        if (loadWeight.HasValue && loadWeight <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(loadWeight),
                "载重必须大于 0。");
        }

        if (vehicleLength.HasValue && vehicleLength > 999.99m)
        {
            throw new ArgumentOutOfRangeException(nameof(vehicleLength));
        }

        if (loadWeight.HasValue && loadWeight > 9999999.999m)
        {
            throw new ArgumentOutOfRangeException(nameof(loadWeight));
        }
    }
}