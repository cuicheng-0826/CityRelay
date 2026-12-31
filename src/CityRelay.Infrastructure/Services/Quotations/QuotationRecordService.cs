using CityRelay.Application.Quotations;
using CityRelay.Application.Quotations.Models;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Quotations;

/// <summary>
/// 报价历史查询服务（DB07）。
/// </summary>
public sealed class QuotationRecordService : IQuotationRecordService
{
    private readonly CityRelayDbContext _dbContext;

    public QuotationRecordService(CityRelayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// 查询指定报价的历史记录，按序号升序返回。
    /// </summary>
    public async Task<IReadOnlyList<QuotationRecordDto>> GetHistoryAsync(
        long requesterUserId,
        long quotationId,
        CancellationToken cancellationToken = default)
    {
        var quotation = await _dbContext.Quotations
            .AsNoTracking()
            .Where(x => x.Id == quotationId)
            .Select(x => new
            {
                x.Id,
                x.FreightId,
                x.DriverId,
                PublisherUserId = x.Freight.PublisherUserId,
                DriverUserId = x.Driver.UserId
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (quotation is null)
        {
            throw new KeyNotFoundException("报价不存在。");
        }

        // 只有货源发布人与报价司机可见历史。
        if (quotation.PublisherUserId != requesterUserId
            && quotation.DriverUserId != requesterUserId)
        {
            throw new InvalidOperationException(
                "只有货源发布人与报价司机可以查看报价历史。");
        }

        var records = await _dbContext.QuotationRecords
            .AsNoTracking()
            .Where(x => x.QuotationId == quotationId)
            .OrderBy(x => x.SequenceNumber)
            .ToListAsync(cancellationToken);

        return records
            .Select(x => new QuotationRecordDto
            {
                Id = x.Id,
                RecordNo = x.RecordNo,
                QuotationId = x.QuotationId,
                SequenceNumber = x.SequenceNumber,
                FreightVersion = x.FreightVersion,
                ActionType = x.ActionType,
                PreviousAmount = x.PreviousAmount,
                CurrentAmount = x.CurrentAmount,
                PreviousStatus = x.PreviousStatus,
                CurrentStatus = x.CurrentStatus,
                OperatorUserId = x.OperatorUserId,
                OperatorType = x.OperatorType,
                Remark = x.Remark,
                CreatedAt = x.CreatedAt
            })
            .ToList();
    }
}
