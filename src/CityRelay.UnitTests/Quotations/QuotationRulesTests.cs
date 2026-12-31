using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.UnitTests.Quotations;

/// <summary>
/// 报价领域规则单元测试。
/// </summary>
[TestClass]
public class QuotationRulesTests
{
    [TestMethod]
    public void CanExecute_DriverModifyAmount_OnlyFromPendingShipperConfirmation()
    {
        Assert.IsTrue(QuotationRules.CanExecute(
            QuotationStatus.PendingShipperConfirmation,
            QuotationRules.QuotationAction.DriverModifyAmount));

        Assert.IsFalse(QuotationRules.CanExecute(
            QuotationStatus.Negotiating,
            QuotationRules.QuotationAction.DriverModifyAmount));

        Assert.IsFalse(QuotationRules.CanExecute(
            QuotationStatus.Rejected,
            QuotationRules.QuotationAction.DriverModifyAmount));
    }

    [TestMethod]
    public void CanExecute_ShipperProposeNegotiation_OnlyFromPendingShipperConfirmation()
    {
        Assert.IsTrue(QuotationRules.CanExecute(
            QuotationStatus.PendingShipperConfirmation,
            QuotationRules.QuotationAction.ShipperProposeNegotiation));

        Assert.IsFalse(QuotationRules.CanExecute(
            QuotationStatus.Negotiating,
            QuotationRules.QuotationAction.ShipperProposeNegotiation));
    }

    [TestMethod]
    public void CanExecute_DriverCounterOffer_OnlyFromNegotiating()
    {
        Assert.IsTrue(QuotationRules.CanExecute(
            QuotationStatus.Negotiating,
            QuotationRules.QuotationAction.DriverCounterOffer));

        Assert.IsFalse(QuotationRules.CanExecute(
            QuotationStatus.PendingShipperConfirmation,
            QuotationRules.QuotationAction.DriverCounterOffer));
    }

    [TestMethod]
    public void CanExecute_DriverAcceptShipperProposal_OnlyFromNegotiating()
    {
        Assert.IsTrue(QuotationRules.CanExecute(
            QuotationStatus.Negotiating,
            QuotationRules.QuotationAction.DriverAcceptShipperProposal));

        Assert.IsFalse(QuotationRules.CanExecute(
            QuotationStatus.PendingShipperConfirmation,
            QuotationRules.QuotationAction.DriverAcceptShipperProposal));
    }

    [TestMethod]
    public void CanExecute_ShipperAccept_FromPendingOrNegotiating()
    {
        Assert.IsTrue(QuotationRules.CanExecute(
            QuotationStatus.PendingShipperConfirmation,
            QuotationRules.QuotationAction.ShipperAccept));

        Assert.IsTrue(QuotationRules.CanExecute(
            QuotationStatus.Negotiating,
            QuotationRules.QuotationAction.ShipperAccept));

        Assert.IsFalse(QuotationRules.CanExecute(
            QuotationStatus.Accepted,
            QuotationRules.QuotationAction.ShipperAccept));
    }

    [TestMethod]
    public void CanExecute_ShipperReject_FromPendingOrNegotiating()
    {
        Assert.IsTrue(QuotationRules.CanExecute(
            QuotationStatus.PendingShipperConfirmation,
            QuotationRules.QuotationAction.ShipperReject));

        Assert.IsTrue(QuotationRules.CanExecute(
            QuotationStatus.Negotiating,
            QuotationRules.QuotationAction.ShipperReject));

        Assert.IsFalse(QuotationRules.CanExecute(
            QuotationStatus.Rejected,
            QuotationRules.QuotationAction.ShipperReject));
    }

    [TestMethod]
    public void CanExecute_DriverWithdraw_FromPendingOrNegotiating()
    {
        Assert.IsTrue(QuotationRules.CanExecute(
            QuotationStatus.PendingShipperConfirmation,
            QuotationRules.QuotationAction.DriverWithdraw));

        Assert.IsTrue(QuotationRules.CanExecute(
            QuotationStatus.Negotiating,
            QuotationRules.QuotationAction.DriverWithdraw));

        Assert.IsFalse(QuotationRules.CanExecute(
            QuotationStatus.Withdrawn,
            QuotationRules.QuotationAction.DriverWithdraw));
    }

    [TestMethod]
    public void GetTargetStatus_ShouldMatchExpectedTransitions()
    {
        Assert.AreEqual(
            QuotationStatus.PendingShipperConfirmation,
            QuotationRules.GetTargetStatus(
                QuotationRules.QuotationAction.DriverModifyAmount));

        Assert.AreEqual(
            QuotationStatus.Negotiating,
            QuotationRules.GetTargetStatus(
                QuotationRules.QuotationAction.ShipperProposeNegotiation));

        Assert.AreEqual(
            QuotationStatus.Negotiating,
            QuotationRules.GetTargetStatus(
                QuotationRules.QuotationAction.DriverCounterOffer));

        Assert.AreEqual(
            QuotationStatus.PendingShipperConfirmation,
            QuotationRules.GetTargetStatus(
                QuotationRules.QuotationAction.DriverAcceptShipperProposal));

        Assert.AreEqual(
            QuotationStatus.Accepted,
            QuotationRules.GetTargetStatus(
                QuotationRules.QuotationAction.ShipperAccept));

        Assert.AreEqual(
            QuotationStatus.Rejected,
            QuotationRules.GetTargetStatus(
                QuotationRules.QuotationAction.ShipperReject));

        Assert.AreEqual(
            QuotationStatus.Withdrawn,
            QuotationRules.GetTargetStatus(
                QuotationRules.QuotationAction.DriverWithdraw));

        Assert.AreEqual(
            QuotationStatus.Invalidated,
            QuotationRules.GetTargetStatus(
                QuotationRules.QuotationAction.SystemInvalidate));
    }

    [TestMethod]
    public void IsTerminalStatus_ShouldBeTrueForRejectedWithdrawnInvalidatedDealed()
    {
        Assert.IsTrue(QuotationRules.IsTerminalStatus(
            QuotationStatus.Rejected));

        Assert.IsTrue(QuotationRules.IsTerminalStatus(
            QuotationStatus.Withdrawn));

        Assert.IsTrue(QuotationRules.IsTerminalStatus(
            QuotationStatus.Invalidated));

        Assert.IsTrue(QuotationRules.IsTerminalStatus(
            QuotationStatus.Dealed));

        Assert.IsFalse(QuotationRules.IsTerminalStatus(
            QuotationStatus.PendingShipperConfirmation));

        Assert.IsFalse(QuotationRules.IsTerminalStatus(
            QuotationStatus.Negotiating));

        Assert.IsFalse(QuotationRules.IsTerminalStatus(
            QuotationStatus.Accepted));
    }

    [TestMethod]
    public void RequiresActiveFlag_ShouldMatchCheckConstraint()
    {
        Assert.IsTrue(QuotationRules.RequiresActiveFlag(
            QuotationStatus.PendingShipperConfirmation));

        Assert.IsTrue(QuotationRules.RequiresActiveFlag(
            QuotationStatus.Negotiating));

        Assert.IsFalse(QuotationRules.RequiresActiveFlag(
            QuotationStatus.Accepted));

        Assert.IsFalse(QuotationRules.RequiresActiveFlag(
            QuotationStatus.Rejected));

        Assert.IsFalse(QuotationRules.RequiresActiveFlag(
            QuotationStatus.Withdrawn));

        Assert.IsFalse(QuotationRules.RequiresActiveFlag(
            QuotationStatus.Invalidated));

        Assert.IsFalse(QuotationRules.RequiresActiveFlag(
            QuotationStatus.Dealed));
    }

    [TestMethod]
    public void IsNewAmountProposal_ShouldOnlyTrueForCounterOfferAndShipperProposal()
    {
        Assert.IsTrue(QuotationRules.IsNewAmountProposal(
            QuotationRules.QuotationAction.DriverCounterOffer));

        Assert.IsTrue(QuotationRules.IsNewAmountProposal(
            QuotationRules.QuotationAction.ShipperProposeNegotiation));

        Assert.IsFalse(QuotationRules.IsNewAmountProposal(
            QuotationRules.QuotationAction.DriverAcceptShipperProposal));

        Assert.IsFalse(QuotationRules.IsNewAmountProposal(
            QuotationRules.QuotationAction.DriverModifyAmount));

        Assert.IsFalse(QuotationRules.IsNewAmountProposal(
            QuotationRules.QuotationAction.ShipperAccept));
    }

    [TestMethod]
    public void ValidateAmount_FixedPricing_RequiresEqualExpectedPrice()
    {
        QuotationRules.ValidateAmount(
            FreightPricingType.Fixed,
            1000.00m,
            1000.00m);

        var exception = Assert.ThrowsException<ArgumentException>(() =>
            QuotationRules.ValidateAmount(
                FreightPricingType.Fixed,
                1000.00m,
                1200.00m));

        StringAssert.Contains(exception.Message, "固定价格");
    }

    [TestMethod]
    public void ValidateAmount_DriverQuotation_AllowsAnyPositiveAmount()
    {
        QuotationRules.ValidateAmount(
            FreightPricingType.DriverQuotation,
            null,
            1200.00m);

        QuotationRules.ValidateAmount(
            FreightPricingType.DriverQuotation,
            null,
            0.01m);
    }

    [TestMethod]
    public void ValidateAmount_FixedNegotiable_AllowsDifferentFromExpectedPrice()
    {
        QuotationRules.ValidateAmount(
            FreightPricingType.FixedNegotiable,
            1000.00m,
            1200.00m);
    }

    [TestMethod]
    public void ValidateAmount_ShouldRejectNonPositiveAmount()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            QuotationRules.ValidateAmount(
                FreightPricingType.DriverQuotation,
                null,
                0m));

        Assert.ThrowsException<ArgumentException>(() =>
            QuotationRules.ValidateAmount(
                FreightPricingType.DriverQuotation,
                null,
                -1m));
    }

    [TestMethod]
    public void ValidateAmount_FixedPricingWithoutExpectedPrice_ShouldThrow()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            QuotationRules.ValidateAmount(
                FreightPricingType.Fixed,
                null,
                1000.00m));
    }

    [TestMethod]
    public void ValidateCurrency_ShouldAcceptSameCodeIgnoringCase()
    {
        QuotationRules.ValidateCurrency("CNY", "cny");

        QuotationRules.ValidateCurrency("CNY", " CNY ");
    }

    [TestMethod]
    public void ValidateCurrency_ShouldRejectDifferentCode()
    {
        var exception = Assert.ThrowsException<ArgumentException>(() =>
            QuotationRules.ValidateCurrency("CNY", "USD"));

        StringAssert.Contains(exception.Message, "币种");
    }

    [TestMethod]
    public void ValidateCurrency_ShouldRejectInvalidLength()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            QuotationRules.ValidateCurrency("CNY", "CN"));
    }

    [TestMethod]
    public void GetActionType_ShouldMapDistinctActionsToDistinctTypes()
    {
        Assert.AreEqual(
            QuotationActionType.DriverModified,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.DriverModifyAmount));

        Assert.AreEqual(
            QuotationActionType.ShipperNegotiationProposed,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.ShipperProposeNegotiation));

        Assert.AreEqual(
            QuotationActionType.DriverCounterOffered,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.DriverCounterOffer));

        Assert.AreEqual(
            QuotationActionType.DriverAcceptedShipperProposal,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.DriverAcceptShipperProposal));

        Assert.AreEqual(
            QuotationActionType.ShipperAccepted,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.ShipperAccept));

        Assert.AreEqual(
            QuotationActionType.ShipperRejected,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.ShipperReject));

        Assert.AreEqual(
            QuotationActionType.DriverWithdrawn,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.DriverWithdraw));

        Assert.AreEqual(
            QuotationActionType.SystemInvalidated,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.SystemInvalidate));
    }

    [TestMethod]
    public void GetActionType_CounterOfferAndAcceptProposal_MustNotBeMixed()
    {
        var counterOffer = QuotationRules.GetActionType(
            QuotationRules.QuotationAction.DriverCounterOffer);

        var acceptProposal = QuotationRules.GetActionType(
            QuotationRules.QuotationAction.DriverAcceptShipperProposal);

        Assert.AreNotEqual(counterOffer, acceptProposal);
    }
}
