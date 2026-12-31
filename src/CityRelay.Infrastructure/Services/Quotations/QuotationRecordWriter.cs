using CityRelay.Domain.Entities.Quotations;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Quotations;

/// <summary>
/// 报价历史写入器。
/// 统一负责并发安全的历史序号分配与报价历史记录落库。
/// </summary>
/// <remarks>
/// 基线 spec REQ-QUOTATION-014 明确禁止使用无锁的
/// MAX(SequenceNumber)+1 方式生成序号。本写入器通过
/// 锁定报价主记录行（UPDLOCK, ROWLOCK）串行化同一报价的
/// 并发写入，使同一报价内的序号严格连续且不重复。
///
/// 调用方 MUST 在事务内调用本写入器，确保报价主表状态更新
/// 与历史记录新增在同一事务中完成。
/// </remarks>
public sealed class QuotationRecordWriter
{
    private readonly CityRelayDbContext _dbContext;

    public QuotationRecordWriter(CityRelayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// 锁定报价主记录并分配下一个历史序号。
    /// MUST 在事务内调用。
    /// </summary>
    /// <param name="quotationId">报价标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>下一个可用序号。</returns>
    public async Task<int> AllocateSequenceNumberAsync(
        long quotationId,
        CancellationToken cancellationToken = default)
    {
        // 锁定报价主记录行：
        // UPDLOCK 保证并发事务对同一报价行串行化，
        // ROWLOCK 避免不必要的表级锁。
        var locked = await _dbContext.Quotations
            .FromSql(
                $"""
                 SELECT * FROM dbo.Quotations WITH (UPDLOCK, ROWLOCK)
                 WHERE Id = {quotationId}
                 """)
            .Select(x => x.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (locked == 0)
        {
            throw new InvalidOperationException("报价记录不存在。");
        }

        var current = await _dbContext.QuotationRecords
            .Where(x => x.QuotationId == quotationId)
            .Select(x => (int?)x.SequenceNumber)
            .MaxAsync(cancellationToken) ?? 0;

        return current + 1;
    }

    /// <summary>
    /// 写入一条报价历史记录。
    /// MUST 在事务内调用。
    /// </summary>
    /// <param name="quotationId">报价标识。</param>
    /// <param name="sequenceNumber">已分配的历史序号。</param>
    /// <param name="freightVersion">货源业务版本。</param>
    /// <param name="actionType">操作动作类型。</param>
    /// <param name="previousAmount">操作前金额。</param>
    /// <param name="currentAmount">操作后金额。</param>
    /// <param name="previousStatus">操作前状态。</param>
    /// <param name="currentStatus">操作后状态。</param>
    /// <param name="operatorUserId">操作人用户标识，系统操作时为空。</param>
    /// <param name="operatorType">操作人类型。</param>
    /// <param name="remark">操作说明。</param>
    /// <param name="createdAt">操作时间。</param>
    public void Write(
        long quotationId,
        int sequenceNumber,
        int freightVersion,
        QuotationActionType actionType,
        decimal? previousAmount,
        decimal? currentAmount,
        byte? previousStatus,
        byte? currentStatus,
        long? operatorUserId,
        OperatorType operatorType,
        string? remark,
        DateTime createdAt)
    {
        var record = new QuotationRecord
        {
            RecordNo = GenerateRecordNo(),
            QuotationId = quotationId,
            SequenceNumber = sequenceNumber,
            FreightVersion = freightVersion,
            ActionType = actionType,
            PreviousAmount = previousAmount,
            CurrentAmount = currentAmount,
            PreviousStatus = previousStatus,
            CurrentStatus = currentStatus,
            OperatorUserId = operatorUserId,
            OperatorType = operatorType,
            Remark = remark,
            CreatedAt = createdAt
        };

        _dbContext.QuotationRecords.Add(record);
    }

    /// <summary>
    /// 生成报价历史编号。
    /// </summary>
    private static string GenerateRecordNo()
    {
        return $"QR{DateTime.UtcNow:yyyyMMddHHmmss}"
               + $"{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }
}
