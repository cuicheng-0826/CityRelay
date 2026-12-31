using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Freights;

/// <summary>
/// 货源上架与审核历史服务实现（DB06）。
/// 取消管理员审核后不再提供提交审核与审核处理，仅保留本人货源历史记录查询。
/// </summary>
public sealed class FreightAuditService : IFreightAuditService
{
    private readonly CityRelayDbContext _dbContext;

    public FreightAuditService(CityRelayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<FreightAuditRecordDto>> GetAuditHistoryAsync(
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

        return await _dbContext.FreightAuditRecords
            .AsNoTracking()
            .Where(x => x.FreightId == freightId)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Select(x => new FreightAuditRecordDto
            {
                Id = x.Id,
                AuditRecordNo = x.AuditRecordNo,
                FreightId = x.FreightId,
                FreightVersion = x.FreightVersion,
                AuditAction = x.AuditAction,
                PreviousAuditStatus = x.PreviousAuditStatus,
                CurrentAuditStatus = x.CurrentAuditStatus,
                AuditRemark = x.AuditRemark,
                OperatorUserId = x.OperatorUserId,
                OperatorType = x.OperatorType,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }
}
