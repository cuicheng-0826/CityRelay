namespace CityRelay.Domain.Enums;

/// <summary>
/// 报价历史操作类型。
/// </summary>
public enum QuotationActionType : byte
{
    /// <summary>
    /// 司机提交报价。
    /// </summary>
    DriverSubmitted = 1,

    /// <summary>
    /// 司机修改报价。
    /// </summary>
    DriverModified = 2,

    /// <summary>
    /// 货主发起议价。
    /// </summary>
    ShipperNegotiationProposed = 3,

    /// <summary>
    /// 司机提出新金额。
    /// </summary>
    DriverCounterOffered = 4,

    /// <summary>
    /// 货主接受报价。
    /// </summary>
    ShipperAccepted = 5,

    /// <summary>
    /// 货主拒绝报价。
    /// </summary>
    ShipperRejected = 6,

    /// <summary>
    /// 司机撤回报价。
    /// </summary>
    DriverWithdrawn = 7,

    /// <summary>
    /// 系统使报价失效。
    /// </summary>
    SystemInvalidated = 8,

    /// <summary>
    /// 系统完成成交。
    /// </summary>
    SystemDealCompleted = 9,

    /// <summary>
    /// 司机接受货主提出的议价金额。
    /// </summary>
    DriverAcceptedShipperProposal = 10
}