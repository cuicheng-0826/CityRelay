using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Rules;

/// <summary>
/// 撮合成交记录业务规则集合。
/// 纯业务规则，不依赖数据库。
/// </summary>
public static class FreightDealRules
{
    /// <summary>
    /// 解除原因与备注的最大长度，与 FreightDeals / FreightDealRecords 列宽一致。
    /// </summary>
    public const int MaxReasonLength = 500;

    /// <summary>
    /// 解除备注的最大长度，与列宽一致。
    /// </summary>
    public const int MaxRemarkLength = 500;

    /// <summary>
    /// 成交动作。
    /// 用于区分状态机语义与历史动作类型。
    /// </summary>
    public enum FreightDealAction
    {
        /// <summary>
        /// 成交创建。
        /// </summary>
        DealCreated = 1,

        /// <summary>
        /// 申请解除。
        /// </summary>
        RequestClose = 2,

        /// <summary>
        /// 确认解除。
        /// </summary>
        ConfirmClose = 3,

        /// <summary>
        /// 拒绝解除。
        /// </summary>
        RejectClose = 4,

        /// <summary>
        /// 管理员取消。
        /// </summary>
        AdminCancel = 5
    }

    /// <summary>
    /// 判断成交状态是否允许执行指定动作。
    /// </summary>
    /// <param name="current">当前成交状态。</param>
    /// <param name="action">待执行动作。</param>
    public static bool CanExecute(
        FreightDealStatus current,
        FreightDealAction action)
    {
        return action switch
        {
            FreightDealAction.RequestClose =>
                current == FreightDealStatus.Active,

            FreightDealAction.ConfirmClose =>
                current == FreightDealStatus.CancellationPending,

            FreightDealAction.RejectClose =>
                current == FreightDealStatus.CancellationPending,

            FreightDealAction.AdminCancel =>
                current is FreightDealStatus.Active
                    or FreightDealStatus.CancellationPending,

            _ => false
        };
    }

    /// <summary>
    /// 获取动作执行后的成交目标状态。
    /// </summary>
    /// <param name="action">待执行动作。</param>
    public static FreightDealStatus GetTargetStatus(
        FreightDealAction action)
    {
        return action switch
        {
            FreightDealAction.DealCreated =>
                FreightDealStatus.Active,

            FreightDealAction.RequestClose =>
                FreightDealStatus.CancellationPending,

            FreightDealAction.ConfirmClose =>
                FreightDealStatus.Cancelled,

            FreightDealAction.RejectClose =>
                FreightDealStatus.Active,

            FreightDealAction.AdminCancel =>
                FreightDealStatus.Closed,

            _ => throw new ArgumentOutOfRangeException(
                nameof(action),
                action,
                "成交动作取值非法。")
        };
    }

    /// <summary>
    /// 判断成交状态是否为终态。
    /// 已解除、已取消不可再流转。
    /// </summary>
    /// <param name="status">成交状态。</param>
    public static bool IsTerminalStatus(FreightDealStatus status)
    {
        return status is FreightDealStatus.Cancelled
            or FreightDealStatus.Closed;
    }

    /// <summary>
    /// 获取成交动作对应的历史动作类型。
    /// </summary>
    /// <param name="action">成交动作。</param>
    public static FreightDealActionType GetActionType(
        FreightDealAction action)
    {
        return action switch
        {
            FreightDealAction.DealCreated =>
                FreightDealActionType.DealCreated,

            FreightDealAction.RequestClose =>
                FreightDealActionType.CloseRequested,

            FreightDealAction.ConfirmClose =>
                FreightDealActionType.CloseConfirmed,

            FreightDealAction.RejectClose =>
                FreightDealActionType.CloseRejected,

            FreightDealAction.AdminCancel =>
                FreightDealActionType.AdminCancelled,

            _ => throw new ArgumentOutOfRangeException(
                nameof(action),
                action,
                "成交动作取值非法。")
        };
    }

    /// <summary>
    /// 判断用户是否为成交当事人（货源发布人或成交司机）。
    /// </summary>
    /// <param name="requesterUserId">请求人用户标识。</param>
    /// <param name="publisherUserId">货源发布人用户标识。</param>
    /// <param name="driverUserId">成交司机用户标识。</param>
    public static bool IsDealParty(
        long requesterUserId,
        long publisherUserId,
        long driverUserId)
    {
        return requesterUserId == publisherUserId
            || requesterUserId == driverUserId;
    }

    /// <summary>
    /// 校验并规整必填原因。
    /// </summary>
    /// <param name="reason">原因文本。</param>
    /// <param name="actionName">动作名称，用于错误提示。</param>
    public static string ValidateReason(string? reason, string actionName)
    {
        var normalized = (reason ?? string.Empty).Trim();

        if (normalized.Length == 0)
        {
            throw new ArgumentException($"{actionName}必须填写原因。");
        }

        if (normalized.Length > MaxReasonLength)
        {
            throw new ArgumentException(
                $"原因长度不能超过 {MaxReasonLength} 个字符。");
        }

        return normalized;
    }

    /// <summary>
    /// 校验并规整可选备注。
    /// 全为空白时视为未填写。
    /// </summary>
    /// <param name="remark">备注文本。</param>
    public static string? ValidateRemark(string? remark)
    {
        var normalized = (remark ?? string.Empty).Trim();

        if (normalized.Length == 0)
        {
            return null;
        }

        if (normalized.Length > MaxRemarkLength)
        {
            throw new ArgumentException(
                $"备注长度不能超过 {MaxRemarkLength} 个字符。");
        }

        return normalized;
    }
}
