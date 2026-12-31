using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Freights;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Freights;

/// <summary>
/// 货源浏览服务实现（DB06）。
/// </summary>
public sealed class FreightBrowseService : IFreightBrowseService
{
    private const int MaxPageSize = 100;

    private readonly CityRelayDbContext _dbContext;
    private readonly SecurityCryptoService _cryptoService;

    public FreightBrowseService(
        CityRelayDbContext dbContext,
        SecurityCryptoService cryptoService)
    {
        _dbContext = dbContext;
        _cryptoService = cryptoService;
    }

    public async Task<FreightPageDto> BrowseAsync(
        long driverUserId,
        BrowseFreightQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.PageIndex < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(query.PageIndex));
        }

        if (query.PageSize < 1 || query.PageSize > MaxPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(query.PageSize));
        }

        var now = DateTime.UtcNow;

        // 当前浏览者对应的有效司机档案主键（已注销档案不作为当前身份）。
        var currentDriverId = await _dbContext.Drivers
            .AsNoTracking()
            .Where(x =>
                x.UserId == driverUserId
                && x.DriverStatus != DriverStatus.Cancelled)
            .OrderByDescending(x => x.Id)
            .Select(x => (long?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var driverIds = currentDriverId.HasValue
            ? new List<long> { currentDriverId.Value }
            : new List<long>();

        var baseQuery = _dbContext.Freights
            .AsNoTracking()
            .Where(x =>
                x.FreightStatus == FreightStatus.Recruiting
                && x.AuditStatus == FreightAuditStatus.Approved
                && (!x.ExpiresAt.HasValue || x.ExpiresAt > now));

        if (!string.IsNullOrWhiteSpace(query.OriginProvinceCode))
        {
            baseQuery = baseQuery.Where(
                x => x.OriginProvinceCode == query.OriginProvinceCode.Trim());
        }

        if (!string.IsNullOrWhiteSpace(query.OriginCityCode))
        {
            baseQuery = baseQuery.Where(
                x => x.OriginCityCode == query.OriginCityCode.Trim());
        }

        if (!string.IsNullOrWhiteSpace(query.DestinationProvinceCode))
        {
            baseQuery = baseQuery.Where(
                x =>
                    x.DestinationProvinceCode
                    == query.DestinationProvinceCode.Trim());
        }

        if (!string.IsNullOrWhiteSpace(query.DestinationCityCode))
        {
            baseQuery = baseQuery.Where(
                x => x.DestinationCityCode == query.DestinationCityCode.Trim());
        }

        if (query.LoadingTimeType.HasValue)
        {
            baseQuery = baseQuery.Where(
                x => x.LoadingTimeType == query.LoadingTimeType.Value);
        }

        if (query.PricingType.HasValue)
        {
            baseQuery = baseQuery.Where(
                x => x.PricingType == query.PricingType.Value);
        }

        if (query.RequiredVehicleType.HasValue)
        {
            baseQuery = baseQuery.Where(
                x => x.RequiredVehicleType == query.RequiredVehicleType.Value);
        }

        // 指定司机可见的货源只对名单内司机可见。
        var assignedFreightIds = driverIds.Count == 0
            ? []
            : await _dbContext.FreightTargets
                .AsNoTracking()
                .Where(x => driverIds.Contains(x.TargetDriverId))
                .Select(x => x.FreightId)
                .Distinct()
                .ToListAsync(cancellationToken);

        var visibleQuery = baseQuery.Where(x =>
            x.VisibilityType != FreightVisibilityType.AssignedDriversOnly
            || assignedFreightIds.Contains(x.Id));

        var totalCount = await visibleQuery.CountAsync(cancellationToken);

        var rows = await visibleQuery
            .Select(x => new
            {
                Freight = x,
                IsAssigned = driverIds.Count > 0
                    && assignedFreightIds.Contains(x.Id)
            })
            .OrderByDescending(x => x.IsAssigned)
            .ThenByDescending(x => x.Freight.PublishedAt)
            .ThenBy(x => x.Freight.Id)
            .Skip((query.PageIndex - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(x => new FreightListItemDto
            {
                Id = x.Freight.Id,
                FreightNo = x.Freight.FreightNo,
                FreightTitle = x.Freight.FreightTitle,
                CargoName = x.Freight.CargoName,
                OriginProvinceCode = x.Freight.OriginProvinceCode,
                OriginCityCode = x.Freight.OriginCityCode,
                DestinationProvinceCode = x.Freight.DestinationProvinceCode,
                DestinationCityCode = x.Freight.DestinationCityCode,
                LoadingTimeType = x.Freight.LoadingTimeType,
                PricingType = x.Freight.PricingType,
                ExpectedPrice = x.Freight.ExpectedPrice,
                CurrencyCode = x.Freight.CurrencyCode,
                VisibilityType = x.Freight.VisibilityType,
                FreightStatus = x.Freight.FreightStatus,
                AuditStatus = x.Freight.AuditStatus,
                FreightVersion = x.Freight.FreightVersion,
                PublishedAt = x.Freight.PublishedAt,
                ExpiresAt = x.Freight.ExpiresAt,
                IsAssignedDriver = x.IsAssigned
            })
            .ToList();

        return new FreightPageDto
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = query.PageIndex,
            PageSize = query.PageSize
        };
    }

    public async Task<FreightDto?> GetDetailAsync(
        long requesterUserId,
        long freightId,
        CancellationToken cancellationToken = default)
    {
        var freight = await _dbContext.Freights
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == freightId, cancellationToken);

        if (freight is null)
        {
            return null;
        }

        // 发布人可见全部敏感信息。
        if (freight.PublisherUserId == requesterUserId)
        {
            return FreightDtoMapper.Map(
                freight,
                includeAllSensitive: true,
                _cryptoService);
        }

        if (!await CanDriverViewAsync(freight, requesterUserId, cancellationToken))
        {
            return null;
        }

        // 司机仅可见起点地址与装货联系电话。
        return FreightDtoMapper.Map(
            freight,
            includeAllSensitive: false,
            _cryptoService);
    }

    private async Task<bool> CanDriverViewAsync(
        Freight freight,
        long requesterUserId,
        CancellationToken cancellationToken)
    {
        if (freight.FreightStatus != FreightStatus.Recruiting
            || freight.AuditStatus != FreightAuditStatus.Approved)
        {
            return false;
        }

        if (freight.ExpiresAt.HasValue && freight.ExpiresAt.Value <= DateTime.UtcNow)
        {
            return false;
        }

        if (freight.VisibilityType != FreightVisibilityType.AssignedDriversOnly)
        {
            return true;
        }

        var driverId = await _dbContext.Drivers
            .AsNoTracking()
            .Where(x =>
                x.UserId == requesterUserId
                && x.DriverStatus != DriverStatus.Cancelled)
            .OrderByDescending(x => x.Id)
            .Select(x => (long?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (driverId is null)
        {
            return false;
        }

        return await _dbContext.FreightTargets
            .AsNoTracking()
            .AnyAsync(
                x =>
                    x.FreightId == freight.Id
                    && x.TargetDriverId == driverId.Value,
                cancellationToken);
    }
}
