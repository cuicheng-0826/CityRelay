using CityRelay.Application.Quotations.Models;

namespace CityRelay.Application.Quotations;

/// <summary>
/// 报价历史查询服务。
/// </summary>
public interface IQuotationRecordService
{
    /// <summary>
    /// 查询指定报价的历史记录，按序号升序返回。
    /// </summary>
    /// <param name="requesterUserId">请求人用户标识。</param>
    /// <param name="quotationId">报价标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<IReadOnlyList<QuotationRecordDto>> GetHistoryAsync(
        long requesterUserId,
        long quotationId,
        CancellationToken cancellationToken = default);
}
