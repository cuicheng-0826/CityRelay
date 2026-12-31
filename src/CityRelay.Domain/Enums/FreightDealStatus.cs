namespace CityRelay.Domain.Enums;

/// <summary>
/// 撮合成交记录状态。
/// 成交记录不代表运输订单。
/// </summary>
public enum FreightDealStatus : byte
{
    /// <summary>
    /// 成交有效。
    /// </summary>
    Active = 1,

    /// <summary>
    /// 解除处理中。
    /// </summary>
    CancellationPending = 2,

    /// <summary>
    /// 已解除。
    /// </summary>
    Cancelled = 3,

    /// <summary>
    /// 已取消。
    /// </summary>
    Closed = 4
}