namespace CityRelay.Domain.Enums;

/// <summary>
/// 成交历史操作类型。
/// 对应 FreightDealRecords.ActionType，取值 1—5。
/// </summary>
public enum FreightDealActionType : byte
{
    /// <summary>
    /// 成交创建。
    /// </summary>
    DealCreated = 1,

    /// <summary>
    /// 申请解除。
    /// </summary>
    CloseRequested = 2,

    /// <summary>
    /// 确认解除。
    /// </summary>
    CloseConfirmed = 3,

    /// <summary>
    /// 拒绝解除。
    /// </summary>
    CloseRejected = 4,

    /// <summary>
    /// 管理员取消。
    /// </summary>
    AdminCancelled = 5
}
