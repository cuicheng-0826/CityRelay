using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.UnitTests.Drivers;

/// <summary>
/// 司机报价资格纯规则单元测试。
/// </summary>
[TestClass]
public class DriverQualificationRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 30);

    [TestMethod]
    public void RequiredCertificateTypes_ShouldContainIdentityCardAndDrivingLicense()
    {
        CollectionAssert.Contains(
            DriverQualificationRules.RequiredCertificateTypes.ToList(),
            DriverCertificateType.IdentityCard);

        CollectionAssert.Contains(
            DriverQualificationRules.RequiredCertificateTypes.ToList(),
            DriverCertificateType.DrivingLicense);
    }

    /// <summary>
    /// 已确认语义：一期资格必备证件只有身份证与驾驶证，
    /// 从业资格证不属于必备项。
    /// </summary>
    [TestMethod]
    public void RequiredCertificateTypes_ShouldNotContainQualificationCertificate()
    {
        CollectionAssert.DoesNotContain(
            DriverQualificationRules.RequiredCertificateTypes.ToList(),
            DriverCertificateType.QualificationCertificate);
    }

    /// <summary>
    /// 已确认语义：一期必备证件集合恰好为两项，避免集合被无意扩张。
    /// </summary>
    [TestMethod]
    public void RequiredCertificateTypes_ShouldContainExactlyTwoTypes()
    {
        Assert.AreEqual(2, DriverQualificationRules.RequiredCertificateTypes.Count);
    }

    [TestMethod]
    public void IsCertificateEffective_WhenApprovedAndNotExpired_ReturnsTrue()
    {
        var result = DriverQualificationRules.IsCertificateEffective(
            DriverCertificateStatus.Approved,
            Today.AddDays(30),
            Today);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsCertificateEffective_WhenApprovedAndExpiryIsToday_ReturnsTrue()
    {
        var result = DriverQualificationRules.IsCertificateEffective(
            DriverCertificateStatus.Approved,
            Today,
            Today);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsCertificateEffective_WhenApprovedWithoutExpiry_ReturnsTrue()
    {
        var result = DriverQualificationRules.IsCertificateEffective(
            DriverCertificateStatus.Approved,
            null,
            Today);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsCertificateEffective_WhenExpired_ReturnsFalse()
    {
        var result = DriverQualificationRules.IsCertificateEffective(
            DriverCertificateStatus.Approved,
            Today.AddDays(-1),
            Today);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsCertificateEffective_WhenPending_ReturnsFalse()
    {
        var result = DriverQualificationRules.IsCertificateEffective(
            DriverCertificateStatus.Pending,
            Today.AddDays(30),
            Today);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsCertificateEffective_WhenNotSubmitted_ReturnsFalse()
    {
        var result = DriverQualificationRules.IsCertificateEffective(
            DriverCertificateStatus.NotSubmitted,
            Today.AddDays(30),
            Today);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsCertificateEffective_WhenRejected_ReturnsFalse()
    {
        var result = DriverQualificationRules.IsCertificateEffective(
            DriverCertificateStatus.Rejected,
            Today.AddDays(30),
            Today);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsDriverProfileQualified_WhenNormalAndApproved_ReturnsTrue()
    {
        var result = DriverQualificationRules.IsDriverProfileQualified(
            DriverStatus.Normal,
            DriverAuditStatus.Approved);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsDriverProfileQualified_WhenDisabled_ReturnsFalse()
    {
        var result = DriverQualificationRules.IsDriverProfileQualified(
            DriverStatus.Disabled,
            DriverAuditStatus.Approved);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsDriverProfileQualified_WhenCancelled_ReturnsFalse()
    {
        var result = DriverQualificationRules.IsDriverProfileQualified(
            DriverStatus.Cancelled,
            DriverAuditStatus.Approved);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsDriverProfileQualified_WhenAuditPending_ReturnsFalse()
    {
        var result = DriverQualificationRules.IsDriverProfileQualified(
            DriverStatus.Normal,
            DriverAuditStatus.Pending);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsDriverProfileQualified_WhenAuditRejected_ReturnsFalse()
    {
        var result = DriverQualificationRules.IsDriverProfileQualified(
            DriverStatus.Normal,
            DriverAuditStatus.Rejected);

        Assert.IsFalse(result);
    }
}
