using CityRelay.Domain.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.UnitTests.Infrastructure;

[TestClass]
public sealed class SystemConfigurationRulesTests
{
    [TestMethod]
    public void Validate_ShouldNormalizeValidConfiguration()
    {
        var result = SystemConfigurationRules.Validate(
            "  FREIGHT_PAGE_SIZE ",
            " 20 ",
            " FREIGHT ",
            " 货源列表分页大小 ");

        Assert.AreEqual("FREIGHT_PAGE_SIZE", result.ConfigKey);
        Assert.AreEqual("FREIGHT", result.ConfigGroup);
        Assert.AreEqual("20", result.ConfigValue);
        Assert.AreEqual("货源列表分页大小", result.ConfigDescription);
    }

    [TestMethod]
    public void Validate_ShouldAllowEmptyOptionalValueAndDescription()
    {
        var result = SystemConfigurationRules.Validate(
            "FEATURE_FLAG",
            "   ",
            "SYSTEM",
            null);

        Assert.AreEqual("FEATURE_FLAG", result.ConfigKey);
        Assert.IsNull(result.ConfigValue);
        Assert.IsNull(result.ConfigDescription);
    }

    [TestMethod]
    public void NormalizeConfigKey_ShouldRejectInvalidFormat()
    {
        Assert.ThrowsException<ArgumentException>(
            () => SystemConfigurationRules.NormalizeConfigKey("freight_page_size"));
        Assert.ThrowsException<ArgumentException>(
            () => SystemConfigurationRules.NormalizeConfigKey("1ABC"));
        Assert.ThrowsException<ArgumentException>(
            () => SystemConfigurationRules.NormalizeConfigKey("A-B"));
        Assert.ThrowsException<ArgumentException>(
            () => SystemConfigurationRules.NormalizeConfigKey(""));
        Assert.ThrowsException<ArgumentException>(
            () => SystemConfigurationRules.NormalizeConfigKey(new string('A', 101)));
    }

    [TestMethod]
    public void LooksLikeSecret_ShouldDetectSensitiveKeys()
    {
        Assert.IsTrue(SystemConfigurationRules.LooksLikeSecret("DB_PASSWORD", "x"));
        Assert.IsTrue(SystemConfigurationRules.LooksLikeSecret("JWT_SECRET", "x"));
        Assert.IsTrue(SystemConfigurationRules.LooksLikeSecret("API_TOKEN", "x"));
        Assert.IsTrue(SystemConfigurationRules.LooksLikeSecret("DB_CONNECTION_STRING", "x"));
        Assert.IsTrue(SystemConfigurationRules.LooksLikeSecret("STORAGE_ACCESSKEY", "x"));
        Assert.IsTrue(SystemConfigurationRules.LooksLikeSecret("PRIVATE_KEY", "x"));

        Assert.IsFalse(SystemConfigurationRules.LooksLikeSecret("FREIGHT_PAGE_SIZE", "20"));
        Assert.IsFalse(SystemConfigurationRules.LooksLikeSecret("MAX_UPLOAD_COUNT", "10"));
    }

    [TestMethod]
    public void LooksLikeSecret_ShouldDetectSensitiveValues()
    {
        Assert.IsTrue(SystemConfigurationRules.LooksLikeSecret(
            "DB_SETTINGS",
            "Server=localhost;Database=CityRelay;User Id=sa;Password=abc"));
        Assert.IsTrue(SystemConfigurationRules.LooksLikeSecret(
            "AUTH_HEADER",
            "Bearer eyJhbGciOiJIUzI1NiJ9.payload.signature"));
        Assert.IsTrue(SystemConfigurationRules.LooksLikeSecret(
            "SOME_VALUE",
            "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.signature"));
        Assert.IsTrue(SystemConfigurationRules.LooksLikeSecret(
            "CERT",
            "-----BEGIN RSA PRIVATE KEY-----"));
        Assert.IsTrue(SystemConfigurationRules.LooksLikeSecret(
            "SOME_SETTING",
            "password=abc123"));

        Assert.IsFalse(SystemConfigurationRules.LooksLikeSecret(
            "MAX_PAGE_SIZE",
            "100"));
        Assert.IsFalse(SystemConfigurationRules.LooksLikeSecret(
            "FREIGHT_AUTO_AUDIT",
            "true"));
    }

    [TestMethod]
    public void Validate_ShouldThrowForSecretAndLengthLimits()
    {
        var secretException = Assert.ThrowsException<InvalidOperationException>(
            () => SystemConfigurationRules.Validate(
                "DB_PASSWORD",
                "abc",
                "DB",
                null));

        Assert.AreEqual(
            SystemConfigurationRules.SecretNotAllowedMessage,
            secretException.Message);

        Assert.ThrowsException<InvalidOperationException>(
            () => SystemConfigurationRules.Validate(
                "DB_SETTINGS",
                "Server=db;Password=abc",
                "DB",
                null));

        Assert.ThrowsException<ArgumentException>(
            () => SystemConfigurationRules.NormalizeConfigValue(new string('v', 2001)));
        Assert.ThrowsException<ArgumentException>(
            () => SystemConfigurationRules.NormalizeConfigDescription(new string('d', 501)));
        Assert.ThrowsException<ArgumentException>(
            () => SystemConfigurationRules.NormalizeConfigGroup(" "));
    }
}
