
using CityRelay.Domain.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.UnitTests.Vehicles;

[TestClass]
public class DriverVehicleAuthorizationPeriodRulesTests
{
    private static readonly DateTime Start1 =
        new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime End1 =
        new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime Start2 =
        new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime End2 =
        new(2026, 1, 1, 16, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void IsOverlapping_WhenPeriodsAreSeparated_ReturnsFalse()
    {
        var result = DriverVehicleAuthorizationPeriodRules.IsOverlapping(
            Start1, End1,
            Start2.AddHours(1), End2);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsOverlapping_WhenPeriodsTouchAtBoundary_ReturnsFalse()
    {
        var result = DriverVehicleAuthorizationPeriodRules.IsOverlapping(
            Start1, End1,
            End1, End2);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsOverlapping_WhenPeriodsPartiallyOverlap_ReturnsTrue()
    {
        var result = DriverVehicleAuthorizationPeriodRules.IsOverlapping(
            Start1, End1,
            End1.AddHours(-1), End2);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsOverlapping_WhenOnePeriodContainsAnother_ReturnsTrue()
    {
        var result = DriverVehicleAuthorizationPeriodRules.IsOverlapping(
            Start1, End2,
            Start1.AddHours(1), End1);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsOverlapping_WhenFirstPeriodHasNoEnd_ReturnsTrue()
    {
        var result = DriverVehicleAuthorizationPeriodRules.IsOverlapping(
            Start1, null,
            Start2, End2);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsOverlapping_WhenSecondPeriodHasNoEnd_ReturnsTrue()
    {
        var result = DriverVehicleAuthorizationPeriodRules.IsOverlapping(
            Start1, End1,
            Start2.AddHours(-1), null);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsOverlapping_WhenBothPeriodsHaveNoEnd_ReturnsTrue()
    {
        var result = DriverVehicleAuthorizationPeriodRules.IsOverlapping(
            Start1, null,
            Start2, null);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsOverlapping_WhenPeriodsOverlapInReverseOrder_ReturnsTrue()
    {
        var result = DriverVehicleAuthorizationPeriodRules.IsOverlapping(
            Start2.AddHours(-1), End2,
            Start1, End1);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void ValidateRange_WhenEndEqualsStart_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            DriverVehicleAuthorizationPeriodRules.ValidateRange(
                Start1, Start1));
    }

    [TestMethod]
    public void ValidateRange_WhenEndEarlierThanStart_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            DriverVehicleAuthorizationPeriodRules.ValidateRange(
                End1, Start1));
    }

    [TestMethod]
    public void ValidateRange_WhenDateTimeIsNotUtc_ThrowsArgumentException()
    {
        var localStart = DateTime.SpecifyKind(
            Start1, DateTimeKind.Local);

        Assert.ThrowsException<ArgumentException>(() =>
            DriverVehicleAuthorizationPeriodRules.ValidateRange(
                localStart, null));
    }
}
