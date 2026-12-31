using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Rules;

/// <summary>
/// 报价与议价业务规则集合。
/// 纯业务规则，不依赖数据库。
/// </summary>
public static class QuotationRules
{
    /// <summary>
    /// 报价动作。
    /// 用于区分「司机修改报价金额」与「司机提出新金额」两种语义相近的操作。
    /// </summary>
    public enum QuotationAction
    {
        /// <summary>
        /// 司机修改报价金额（状态保持待货主确认）。
        /// </summary>
        DriverModifyAmount = 1,

        /// <summary>
        /// 货主发起议价。
        /// </summary>
        ShipperProposeNegotiation = 2,

        /// <summary>
        /// 司机提出新金额（状态保持议价中）。
        /// </summary>
        DriverCounterOffer = 3,

        /// <summary>
        /// 司机接受货主提出的议价金额。
        /// </summary>
        DriverAcceptShipperProposal = 4,

        /// <summary>
        /// 货主接受报价。
        /// </summary>
        ShipperAccept = 5,

        /// <summary>
        /// 货主拒绝报价。
        /// </summary>
        ShipperReject = 6,

        /// <summary>
        /// 司机撤回报价。
        /// </summary>
        DriverWithdraw = 7,

        /// <summary>
        /// 系统失效报价。
        /// </summary>
        SystemInvalidate = 8
    }

    /// <summary>
    /// 判断报价状态是否允许执行指定动作。
    /// </summary>
    /// <param name="current">当前报价状态。</param>
    /// <param name="action">待执行动作。</param>
    public static bool CanExecute(
        QuotationStatus current,
        QuotationAction action)
    {
        return action switch
        {
            QuotationAction.DriverModifyAmount =>
                current == QuotationStatus.PendingShipperConfirmation,

            QuotationAction.ShipperProposeNegotiation =>
                current == QuotationStatus.PendingShipperConfirmation,

            QuotationAction.DriverCounterOffer =>
                current == QuotationStatus.Negotiating,

            QuotationAction.DriverAcceptShipperProposal =>
                current == QuotationStatus.Negotiating,

            QuotationAction.ShipperAccept =>
                current is QuotationStatus.PendingShipperConfirmation
                    or QuotationStatus.Negotiating,

            QuotationAction.ShipperReject =>
                current is QuotationStatus.PendingShipperConfirmation
                    or QuotationStatus.Negotiating,

            QuotationAction.DriverWithdraw =>
                current is QuotationStatus.PendingShipperConfirmation
                    or QuotationStatus.Negotiating,

            QuotationAction.SystemInvalidate =>
                current is QuotationStatus.PendingShipperConfirmation
                    or QuotationStatus.Negotiating,

            _ => false
        };
    }

    /// <summary>
    /// 获取动作执行后的报价目标状态。
    /// </summary>
    /// <param name="action">待执行动作。</param>
    public static QuotationStatus GetTargetStatus(
        QuotationAction action)
    {
        return action switch
        {
            QuotationAction.DriverModifyAmount =>
                QuotationStatus.PendingShipperConfirmation,

            QuotationAction.ShipperProposeNegotiation =>
                QuotationStatus.Negotiating,

            QuotationAction.DriverCounterOffer =>
                QuotationStatus.Negotiating,

            QuotationAction.DriverAcceptShipperProposal =>
                QuotationStatus.PendingShipperConfirmation,

            QuotationAction.ShipperAccept =>
                QuotationStatus.Accepted,

            QuotationAction.ShipperReject =>
                QuotationStatus.Rejected,

            QuotationAction.DriverWithdraw =>
                QuotationStatus.Withdrawn,

            QuotationAction.SystemInvalidate =>
                QuotationStatus.Invalidated,

            _ => throw new ArgumentOutOfRangeException(
                nameof(action),
                action,
                "报价动作取值非法。")
        };
    }

    /// <summary>
    /// 判断报价状态是否为终态。
    /// 已拒绝、已撤回、已失效、已成交不可再流转。
    /// </summary>
    public static bool IsTerminalStatus(QuotationStatus status)
    {
        return status is QuotationStatus.Rejected
            or QuotationStatus.Withdrawn
            or QuotationStatus.Invalidated
            or QuotationStatus.Dealed;
    }

    /// <summary>
    /// 判断指定状态是否占用待处理报价名额。
    /// 与基线 CK_Quotations_Active 约束保持一致：
    /// 状态 1、2 占用名额，状态 3—7 不占用。
    /// </summary>
    public static bool RequiresActiveFlag(QuotationStatus status)
    {
        return status is QuotationStatus.PendingShipperConfirmation
            or QuotationStatus.Negotiating;
    }

    /// <summary>
    /// 判断动作是否属于「提出新金额」。
    /// 只有提出新金额才递增议价轮次。
    /// </summary>
    public static bool IsNewAmountProposal(QuotationAction action)
    {
        return action is QuotationAction.DriverCounterOffer
            or QuotationAction.ShipperProposeNegotiation;
    }

    /// <summary>
    /// 校验报价金额。
    /// 金额必须大于零；固定价格模式下金额必须等于货源预期价格。
    /// </summary>
    /// <param name="pricingType">货源定价模式。</param>
    /// <param name="expectedPrice">货源预期价格，固定价格模式下必填。</param>
    /// <param name="amount">报价金额。</param>
    public static void ValidateAmount(
        FreightPricingType pricingType,
        decimal? expectedPrice,
        decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentException("报价金额必须大于零。");
        }

        if (pricingType == FreightPricingType.Fixed)
        {
            if (!expectedPrice.HasValue)
            {
                throw new ArgumentException(
                    "货源定价模式为固定价格时缺少预期价格，无法校验报价金额。");
            }

            if (amount != expectedPrice.Value)
            {
                throw new ArgumentException(
                    "货源定价模式为固定价格，报价金额必须等于货源预期价格。");
            }
        }
    }

    /// <summary>
    /// 校验报价币种与货源币种一致。
    /// </summary>
    /// <param name="freightCurrencyCode">货源币种。</param>
    /// <param name="quotationCurrencyCode">报价币种。</param>
    public static void ValidateCurrency(
        string freightCurrencyCode,
        string quotationCurrencyCode)
    {
        var freight = (freightCurrencyCode ?? string.Empty)
            .Trim()
            .ToUpperInvariant();

        var quotation = (quotationCurrencyCode ?? string.Empty)
            .Trim()
            .ToUpperInvariant();

        if (quotation.Length != 3)
        {
            throw new ArgumentException("报价币种必须是 3 位字母数字组合。");
        }

        if (!string.Equals(
                freight,
                quotation,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("报价币种必须与货源币种一致。");
        }
    }

    /// <summary>
    /// 获取报价动作对应的历史动作类型。
    /// </summary>
    /// <param name="action">报价动作。</param>
    public static QuotationActionType GetActionType(
        QuotationAction action)
    {
        return action switch
        {
            QuotationAction.DriverModifyAmount =>
                QuotationActionType.DriverModified,

            QuotationAction.ShipperProposeNegotiation =>
                QuotationActionType.ShipperNegotiationProposed,

            QuotationAction.DriverCounterOffer =>
                QuotationActionType.DriverCounterOffered,

            QuotationAction.DriverAcceptShipperProposal =>
                QuotationActionType.DriverAcceptedShipperProposal,

            QuotationAction.ShipperAccept =>
                QuotationActionType.ShipperAccepted,

            QuotationAction.ShipperReject =>
                QuotationActionType.ShipperRejected,

            QuotationAction.DriverWithdraw =>
                QuotationActionType.DriverWithdrawn,

            QuotationAction.SystemInvalidate =>
                QuotationActionType.SystemInvalidated,

            _ => throw new ArgumentOutOfRangeException(
                nameof(action),
                action,
                "报价动作取值非法。")
        };
    }
}
