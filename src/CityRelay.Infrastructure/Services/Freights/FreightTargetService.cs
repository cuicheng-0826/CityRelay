using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Freights;

/// <summary>
/// 货源指定司机名单服务实现（DB06）。
/// </summary>
public sealed class FreightTargetService : IFreightTargetService
{
    private readonly CityRelayDbContext _dbContext;

    public FreightTargetService(CityRelayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<long> AddAsync(
        long publisherUserId,
        long freightId,
        AddFreightTargetRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.TargetDriverId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request));
        }

        var freight = await _dbContext.Freights
            .SingleOrDefaultAsync(
                x => x.Id == freightId && x.PublisherUserId == publisherUserId,
                cancellationToken);

        if (freight is null)
        {
            throw new KeyNotFoundException("货源不存在或无权操作。");
        }

        if (freight.VisibilityType == FreightVisibilityType.Public)
        {
            throw new InvalidOperationException(
                "公开可见的货源不允许维护指定司机名单。");
        }

        if (freight.FreightStatus == FreightStatus.Dealed)
        {
            throw new InvalidOperationException(
                "已成交货源不允许维护指定司机名单。");
        }

        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == request.TargetDriverId,
                cancellationToken);

        if (driver is null)
        {
            throw new KeyNotFoundException("指定司机不存在。");
        }

        if (driver.DriverStatus == DriverStatus.Cancelled)
        {
            throw new InvalidOperationException(
                "不能指定已注销的司机档案。");
        }

        var hasTarget = await _dbContext.FreightTargets
            .AnyAsync(
                x =>
                    x.FreightId == freightId
                    && x.TargetDriverId == request.TargetDriverId,
                cancellationToken);

        if (hasTarget)
        {
            throw new InvalidOperationException(
                "该司机已在指定名单中，不能重复添加。");
        }

        var target = new FreightTarget
        {
            FreightId = freightId,
            TargetDriverId = request.TargetDriverId,
            CreatedByUserId = publisherUserId,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.FreightTargets.Add(target);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // UQ_FreightTargets_Freight_Driver 唯一约束兜底并发添加。
            throw new InvalidOperationException(
                "该司机已在指定名单中，不能重复添加。");
        }

        return target.Id;
    }

    public async Task RemoveAsync(
        long publisherUserId,
        long freightId,
        RemoveFreightTargetRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var freight = await _dbContext.Freights
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == freightId && x.PublisherUserId == publisherUserId,
                cancellationToken);

        if (freight is null)
        {
            throw new KeyNotFoundException("货源不存在或无权操作。");
        }

        if (freight.VisibilityType == FreightVisibilityType.Public)
        {
            throw new InvalidOperationException(
                "公开可见的货源不允许维护指定司机名单。");
        }

        var target = await _dbContext.FreightTargets
            .SingleOrDefaultAsync(
                x =>
                    x.FreightId == freightId
                    && x.TargetDriverId == request.TargetDriverId,
                cancellationToken);

        if (target is null)
        {
            throw new KeyNotFoundException("指定司机不在该货源的名单中。");
        }

        _dbContext.FreightTargets.Remove(target);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FreightTargetDto>> GetListAsync(
        long publisherUserId,
        long freightId,
        CancellationToken cancellationToken = default)
    {
        var ownsFreight = await _dbContext.Freights
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == freightId && x.PublisherUserId == publisherUserId,
                cancellationToken);

        if (!ownsFreight)
        {
            return [];
        }

        return await _dbContext.FreightTargets
            .AsNoTracking()
            .Where(x => x.FreightId == freightId)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Select(x => new FreightTargetDto
            {
                Id = x.Id,
                FreightId = x.FreightId,
                TargetDriverId = x.TargetDriverId,
                TargetDriverName = x.TargetDriver.DriverName,
                CreatedByUserId = x.CreatedByUserId,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }
}
