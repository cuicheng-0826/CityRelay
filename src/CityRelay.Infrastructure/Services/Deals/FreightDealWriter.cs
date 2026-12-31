using CityRelay.Domain.Entities.Deals;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Deals;

/// <summary>
/// 成交历史写入器。
/// 统一负责并发安全的历史序号分配与成交历史记录落库。
/// </summary>
/// <remarks>
/// 基线 spec REQ-DEAL-012 要求历史序号采用并发安全的生成方式。
/// 本写入器通过锁定成交主记录行（UPDLOCK, ROWLOCK）串行化同一成交的
/// 并发写入，使同一成交内的序号严格连续且不重复。
///
/// 调用方 MUST 在事务内调用本写入器，确保成交主表状态更新
/// 与历史记录新增在同一事务中完成。
/// </remarks>
public sealed class FreightDealWriter
{
    private readonly CityRelayDbContext _dbContext;

    public FreightDealWriter(CityRelayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// 锁定成交主记录并分配下一个历史序号。
    /// MUST 在事务内调用。
    /// </summary>
    /// <param name="dealId">成交标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>下一个可用序号。</returns>
    public async Task<int> AllocateSequenceNumberAsync(
        long dealId,
        CancellationToken cancellationToken = default)
    {
        // 锁定成交主记录行：
        // UPDLOCK 保证并发事务对同一成交行串行化，
        // ROWLOCK 避免不必要的表级锁。
        var locked = await _dbContext.FreightDeals
            .FromSql(
                $"""
                 SELECT * FROM dbo.FreightDeals WITH (UPDLOCK, ROWLOCK)
                 WHERE Id = {dealId}
                 """)
            .Select(x => x.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (locked == 0)
        {
            throw new InvalidOperationException("成交记录不存在。");
        }

        var current = await _dbContext.FreightDealRecords
            .Where(x => x.DealId == dealId)
            .Select(x => (int?)x.SequenceNumber)
            .MaxAsync(cancellationToken) ?? 0;

        return current + 1;
    }

    /// <summary>
    /// 写入一条成交历史记录。
    /// MUST 在事务内调用。
    /// </summary>
    /// <param name="dealId">成交标识。</param>
    /// <param name="sequenceNumber">已分配的历史序号。</param>
    /// <param name="actionType">操作动作类型。</param>
    /// <param name="previousDealStatus">操作前成交状态。</param>
    /// <param name="currentDealStatus">操作后成交状态。</param>
    /// <param name="operatorUserId">操作人用户标识。</param>
    /// <param name="operatorType">操作人类型。</param>
    /// <param name="reason">原因。</param>
    /// <param name="remark">备注。</param>
    /// <param name="createdAt">操作时间。</param>
    public void Write(
        long dealId,
        int sequenceNumber,
        FreightDealActionType actionType,
        FreightDealStatus? previousDealStatus,
        FreightDealStatus currentDealStatus,
        long? operatorUserId,
        OperatorType operatorType,
        string? reason,
        string? remark,
        DateTime createdAt)
    {
        var record = new FreightDealRecord
        {
            RecordNo = GenerateRecordNo(),
            DealId = dealId,
            SequenceNumber = sequenceNumber,
            ActionType = actionType,
            PreviousDealStatus = previousDealStatus,
            CurrentDealStatus = currentDealStatus,
            OperatorUserId = operatorUserId,
            OperatorType = operatorType,
            Reason = reason,
            Remark = remark,
            CreatedAt = createdAt
        };

        _dbContext.FreightDealRecords.Add(record);
    }

    /// <summary>
    /// 生成成交历史编号。
    /// </summary>
    private static string GenerateRecordNo()
    {
        return $"DR{DateTime.UtcNow:yyyyMMddHHmmss}"
               + $"{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }
}
