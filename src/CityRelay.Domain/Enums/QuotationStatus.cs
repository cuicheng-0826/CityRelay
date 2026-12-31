namespace CityRelay.Domain.Enums;

/// <summary>
/// 司机报价状态。
/// </summary>
public enum QuotationStatus : byte
{
    /// <summary>
    /// 待货主确认。
    /// </summary>
    PendingShipperConfirmation = 1,

    /// <summary>
    /// 议价中。
    /// </summary>
    Negotiating = 2,

    /// <summary>
    /// 已接受。
    /// </summary>
    Accepted = 3,

    /// <summary>
    /// 已拒绝。
    /// </summary>
    Rejected = 4,

    /// <summary>
    /// 已撤回。
    /// </summary>
    Withdrawn = 5,

    /// <summary>
    /// 已失效。
    /// </summary>
    Invalidated = 6,

    /// <summary>
    /// 已成交。
    /// </summary>
    Dealed = 7
}