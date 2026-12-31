using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.UnitTests.Deals;

/// <summary>
/// 成交领域规则单元测试。
/// </summary>
[TestClass]
public class FreightDealRulesTests
{
    [TestMethod]
    public void CanExecute_RequestClose_OnlyFromActive()
    {
        Assert.IsTrue(FreightDealRules.CanExecute(
            FreightDealStatus.Active,
            FreightDealRules.FreightDealAction.RequestClose));

        Assert.IsFalse(FreightDealRules.CanExecute(
            FreightDealStatus.CancellationPending,
            FreightDealRules.FreightDealAction.RequestClose));

        Assert.IsFalse(FreightDealRules.CanExecute(
            FreightDealStatus.Cancelled,
            FreightDealRules.FreightDealAction.RequestClose));

        Assert.IsFalse(FreightDealRules.CanExecute(
            FreightDealStatus.Closed,
            FreightDealRules.FreightDealAction.RequestClose));
    }

    [TestMethod]
    public void CanExecute_ConfirmClose_OnlyFromCancellationPending()
    {
        Assert.IsTrue(FreightDealRules.CanExecute(
            FreightDealStatus.CancellationPending,
            FreightDealRules.FreightDealAction.ConfirmClose));

        Assert.IsFalse(FreightDealRules.CanExecute(
            FreightDealStatus.Active,
            FreightDealRules.FreightDealAction.ConfirmClose));
    }

    [TestMethod]
    public void CanExecute_RejectClose_OnlyFromCancellationPending()
    {
        Assert.IsTrue(FreightDealRules.CanExecute(
            FreightDealStatus.CancellationPending,
            FreightDealRules.FreightDealAction.RejectClose));

        Assert.IsFalse(FreightDealRules.CanExecute(
            FreightDealStatus.Active,
            FreightDealRules.FreightDealAction.RejectClose));
    }

    [TestMethod]
    public void CanExecute_AdminCancel_FromActiveOrCancellationPending()
    {
        Assert.IsTrue(FreightDealRules.CanExecute(
            FreightDealStatus.Active,
            FreightDealRules.FreightDealAction.AdminCancel));

        Assert.IsTrue(FreightDealRules.CanExecute(
            FreightDealStatus.CancellationPending,
            FreightDealRules.FreightDealAction.AdminCancel));

        Assert.IsFalse(FreightDealRules.CanExecute(
            FreightDealStatus.Cancelled,
            FreightDealRules.FreightDealAction.AdminCancel));

        Assert.IsFalse(FreightDealRules.CanExecute(
            FreightDealStatus.Closed,
            FreightDealRules.FreightDealAction.AdminCancel));
    }

    [TestMethod]
    public void CanExecute_TerminalStates_AllowNoAction()
    {
        foreach (var status in new[]
                 {
                     FreightDealStatus.Cancelled,
                     FreightDealStatus.Closed
                 })
        {
            foreach (var action in Enum.GetValues<
                         FreightDealRules.FreightDealAction>())
            {
                Assert.IsFalse(
                    FreightDealRules.CanExecute(status, action),
                    $"{status} 状态不应允许 {action}。");
            }
        }
    }

    [TestMethod]
    public void GetTargetStatus_ShouldMapAllActions()
    {
        Assert.AreEqual(
            FreightDealStatus.Active,
            FreightDealRules.GetTargetStatus(
                FreightDealRules.FreightDealAction.DealCreated));

        Assert.AreEqual(
            FreightDealStatus.CancellationPending,
            FreightDealRules.GetTargetStatus(
                FreightDealRules.FreightDealAction.RequestClose));

        Assert.AreEqual(
            FreightDealStatus.Cancelled,
            FreightDealRules.GetTargetStatus(
                FreightDealRules.FreightDealAction.ConfirmClose));

        Assert.AreEqual(
            FreightDealStatus.Active,
            FreightDealRules.GetTargetStatus(
                FreightDealRules.FreightDealAction.RejectClose));

        Assert.AreEqual(
            FreightDealStatus.Closed,
            FreightDealRules.GetTargetStatus(
                FreightDealRules.FreightDealAction.AdminCancel));
    }

    [TestMethod]
    public void GetActionType_ShouldMapAllActions()
    {
        Assert.AreEqual(
            FreightDealActionType.DealCreated,
            FreightDealRules.GetActionType(
                FreightDealRules.FreightDealAction.DealCreated));

        Assert.AreEqual(
            FreightDealActionType.CloseRequested,
            FreightDealRules.GetActionType(
                FreightDealRules.FreightDealAction.RequestClose));

        Assert.AreEqual(
            FreightDealActionType.CloseConfirmed,
            FreightDealRules.GetActionType(
                FreightDealRules.FreightDealAction.ConfirmClose));

        Assert.AreEqual(
            FreightDealActionType.CloseRejected,
            FreightDealRules.GetActionType(
                FreightDealRules.FreightDealAction.RejectClose));

        Assert.AreEqual(
            FreightDealActionType.AdminCancelled,
            FreightDealRules.GetActionType(
                FreightDealRules.FreightDealAction.AdminCancel));
    }

    [TestMethod]
    public void IsTerminalStatus_TrueOnlyForCancelledAndClosed()
    {
        Assert.IsTrue(FreightDealRules.IsTerminalStatus(
            FreightDealStatus.Cancelled));

        Assert.IsTrue(FreightDealRules.IsTerminalStatus(
            FreightDealStatus.Closed));

        Assert.IsFalse(FreightDealRules.IsTerminalStatus(
            FreightDealStatus.Active));

        Assert.IsFalse(FreightDealRules.IsTerminalStatus(
            FreightDealStatus.CancellationPending));
    }

    [TestMethod]
    public void IsDealParty_ShouldRecognizePublisherAndDriver()
    {
        Assert.IsTrue(FreightDealRules.IsDealParty(10, 10, 20));
        Assert.IsTrue(FreightDealRules.IsDealParty(20, 10, 20));
        Assert.IsFalse(FreightDealRules.IsDealParty(30, 10, 20));
    }

    [TestMethod]
    public void ValidateReason_BlankShouldThrow()
    {
        Assert.ThrowsException<ArgumentException>(
            () => FreightDealRules.ValidateReason(null, "申请解除"));

        Assert.ThrowsException<ArgumentException>(
            () => FreightDealRules.ValidateReason("   ", "申请解除"));
    }

    [TestMethod]
    public void ValidateReason_ShouldTrimAndEnforceMaxLength()
    {
        Assert.AreEqual(
            "原因",
            FreightDealRules.ValidateReason("  原因  ", "申请解除"));

        var max = new string('a', FreightDealRules.MaxReasonLength);
        Assert.AreEqual(
            max,
            FreightDealRules.ValidateReason(max, "申请解除"));

        var tooLong = new string(
            'a',
            FreightDealRules.MaxReasonLength + 1);

        Assert.ThrowsException<ArgumentException>(
            () => FreightDealRules.ValidateReason(tooLong, "申请解除"));
    }

    [TestMethod]
    public void ValidateRemark_BlankBecomesNullAndEnforcesMaxLength()
    {
        Assert.IsNull(FreightDealRules.ValidateRemark(null));
        Assert.IsNull(FreightDealRules.ValidateRemark("  "));
        Assert.AreEqual("备注", FreightDealRules.ValidateRemark(" 备注 "));

        var tooLong = new string(
            'b',
            FreightDealRules.MaxRemarkLength + 1);

        Assert.ThrowsException<ArgumentException>(
            () => FreightDealRules.ValidateRemark(tooLong));
    }
}
