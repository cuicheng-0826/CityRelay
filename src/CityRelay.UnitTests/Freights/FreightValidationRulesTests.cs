using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.UnitTests.Freights;

/// <summary>
/// 货源信息校验纯规则单元测试。
/// </summary>
[TestClass]
public class FreightValidationRulesTests
{
    [TestMethod]
    public void ValidateQuantityPair_WhenBothNull_ReturnsNormally()
    {
        FreightValidationRules.ValidateQuantityPair("重量", null, null);
    }

    [TestMethod]
    public void ValidateQuantityPair_WhenBothPresent_ReturnsNormally()
    {
        FreightValidationRules.ValidateQuantityPair("重量", 10.5m, 1);
    }

    [TestMethod]
    public void ValidateQuantityPair_WhenValueWithoutUnit_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidateQuantityPair("重量", 10.5m, null));
    }

    [TestMethod]
    public void ValidateQuantityPair_WhenUnitWithoutValue_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidateQuantityPair("体积", null, 1));
    }

    [TestMethod]
    public void ValidateQuantityPair_WhenValueIsZero_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidateQuantityPair("数量", 0m, 1));
    }

    [TestMethod]
    public void ValidateQuantityPair_WhenValueIsNegative_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidateQuantityPair("数量", -1m, 1));
    }

    [TestMethod]
    public void ValidateLoadingTimeRange_WhenSpecifiedRangeWithValidRange_ReturnsNormally()
    {
        var start = new DateTime(2026, 12, 30, 8, 0, 0, DateTimeKind.Utc);
        var end = start.AddHours(4);

        FreightValidationRules.ValidateLoadingTimeRange(
            FreightLoadingTimeType.SpecifiedRange,
            start,
            end);
    }

    [TestMethod]
    public void ValidateLoadingTimeRange_WhenSpecifiedRangeWithoutEnd_ThrowsArgumentException()
    {
        var start = new DateTime(2026, 12, 30, 8, 0, 0, DateTimeKind.Utc);

        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidateLoadingTimeRange(
                FreightLoadingTimeType.SpecifiedRange,
                start,
                null));
    }

    [TestMethod]
    public void ValidateLoadingTimeRange_WhenEndBeforeStart_ThrowsArgumentException()
    {
        var start = new DateTime(2026, 12, 30, 8, 0, 0, DateTimeKind.Utc);

        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidateLoadingTimeRange(
                FreightLoadingTimeType.SpecifiedRange,
                start,
                start.AddHours(-1)));
    }

    [TestMethod]
    public void ValidateLoadingTimeRange_WhenNegotiableWithTime_ThrowsArgumentException()
    {
        var start = new DateTime(2026, 12, 30, 8, 0, 0, DateTimeKind.Utc);

        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidateLoadingTimeRange(
                FreightLoadingTimeType.Negotiable,
                start,
                start.AddHours(2)));
    }

    [TestMethod]
    public void ValidateLoadingTimeRange_WhenAsSoonAsPossibleWithoutTime_ReturnsNormally()
    {
        FreightValidationRules.ValidateLoadingTimeRange(
            FreightLoadingTimeType.AsSoonAsPossible,
            null,
            null);
    }

    [TestMethod]
    public void ValidatePricing_WhenFixedWithoutPrice_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidatePricing(
                FreightPricingType.Fixed,
                null));
    }

    [TestMethod]
    public void ValidatePricing_WhenFixedWithZeroPrice_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidatePricing(
                FreightPricingType.Fixed,
                0m));
    }

    [TestMethod]
    public void ValidatePricing_WhenFixedNegotiableWithPrice_ReturnsNormally()
    {
        FreightValidationRules.ValidatePricing(
            FreightPricingType.FixedNegotiable,
            1500m);
    }

    [TestMethod]
    public void ValidatePricing_WhenDriverQuotationWithPrice_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidatePricing(
                FreightPricingType.DriverQuotation,
                1500m));
    }

    [TestMethod]
    public void ValidatePricing_WhenDriverQuotationWithoutPrice_ReturnsNormally()
    {
        FreightValidationRules.ValidatePricing(
            FreightPricingType.DriverQuotation,
            null);
    }

    [TestMethod]
    public void ValidateRegion_WhenProvinceMissing_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidateRegion("起点", null, "1101"));
    }

    [TestMethod]
    public void ValidateRegion_WhenCityMissing_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.ValidateRegion("起点", "11", "  "));
    }

    [TestMethod]
    public void ValidateRegion_WhenProvinceAndCityPresent_ReturnsNormally()
    {
        FreightValidationRules.ValidateRegion("起点", "11", "1101");
    }

    [TestMethod]
    public void RequiresVersionIncrement_WhenCargoNameChanged_ReturnsTrue()
    {
        var result = FreightValidationRules.RequiresVersionIncrement(
            new[] { nameof(CityRelay.Domain.Entities.Freights.Freight.CargoName) });

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void RequiresVersionIncrement_WhenOnlyTitleChanged_ReturnsFalse()
    {
        var result = FreightValidationRules.RequiresVersionIncrement(
            new[]
            {
                nameof(CityRelay.Domain.Entities.Freights.Freight.FreightTitle)
            });

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void RequiresVersionIncrement_WhenVisibilityChanged_ReturnsFalse()
    {
        var result = FreightValidationRules.RequiresVersionIncrement(
            new[]
            {
                nameof(CityRelay.Domain.Entities.Freights.Freight.VisibilityType)
            });

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void RequiresVersionIncrement_WhenWeightChanged_ReturnsTrue()
    {
        var result = FreightValidationRules.RequiresVersionIncrement(
            new[] { nameof(CityRelay.Domain.Entities.Freights.Freight.Weight) });

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void NormalizeCurrencyCode_WhenNull_ReturnsCny()
    {
        Assert.AreEqual(
            "CNY",
            FreightValidationRules.NormalizeCurrencyCode(null));
    }

    [TestMethod]
    public void NormalizeCurrencyCode_WhenLowerCase_UpperCases()
    {
        Assert.AreEqual(
            "USD",
            FreightValidationRules.NormalizeCurrencyCode("usd"));
    }

    [TestMethod]
    public void NormalizeCurrencyCode_WhenInvalidLength_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.NormalizeCurrencyCode("US"));
    }

    [TestMethod]
    public void NormalizeCurrencyCode_WhenContainsNonAlphanumeric_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            FreightValidationRules.NormalizeCurrencyCode("U$D"));
    }
}
