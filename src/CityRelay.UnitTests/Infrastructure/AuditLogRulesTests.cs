using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.UnitTests.Infrastructure;

[TestClass]
public sealed class AuditLogRulesTests
{
    [TestMethod]
    public void ValidateActor_ShouldEnforceActorTypeAndUserIdConsistency()
    {
        AuditLogRules.ValidateActor(AuditOperatorType.NormalUser, 1);
        AuditLogRules.ValidateActor(AuditOperatorType.PlatformAdmin, 10);
        AuditLogRules.ValidateActor(AuditOperatorType.System, null);

        Assert.ThrowsException<ArgumentException>(
            () => AuditLogRules.ValidateActor(AuditOperatorType.NormalUser, null));
        Assert.ThrowsException<ArgumentException>(
            () => AuditLogRules.ValidateActor(AuditOperatorType.PlatformAdmin, 0));
        Assert.ThrowsException<ArgumentException>(
            () => AuditLogRules.ValidateActor(AuditOperatorType.System, 1));
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => AuditLogRules.ValidateActor((AuditOperatorType)9, 1));
    }

    [TestMethod]
    public void ValidateCode_ShouldTrimAndEnforceLength()
    {
        Assert.AreEqual(
            "FILE",
            AuditLogRules.ValidateCode(" FILE ", AuditLogRules.ModuleCodeMaxLength, "module"));

        Assert.ThrowsException<ArgumentException>(
            () => AuditLogRules.ValidateCode(" ", 10, "module"));
        Assert.ThrowsException<ArgumentException>(
            () => AuditLogRules.ValidateCode(new string('A', 11), 10, "module"));
    }

    [TestMethod]
    public void NormalizeTraceId_ShouldGenerateWhenMissingAndTruncateWhenLong()
    {
        var generated = AuditLogRules.NormalizeTraceId(null);
        Assert.AreEqual(32, generated.Length);

        var generatedFromBlank = AuditLogRules.NormalizeTraceId("  ");
        Assert.AreEqual(32, generatedFromBlank.Length);

        Assert.AreEqual("trace-1", AuditLogRules.NormalizeTraceId(" trace-1 "));

        var longTraceId = new string('x', 80);
        Assert.AreEqual(
            AuditLogRules.TraceIdMaxLength,
            AuditLogRules.NormalizeTraceId(longTraceId).Length);
    }

    [TestMethod]
    public void SanitizeSummary_ShouldRedactSensitiveContent()
    {
        Assert.IsNull(AuditLogRules.SanitizeSummary(null));
        Assert.IsNull(AuditLogRules.SanitizeSummary("   "));

        var withPassword = AuditLogRules.SanitizeSummary("登录失败 password=abc123，请重试");
        Assert.IsNotNull(withPassword);
        Assert.IsFalse(withPassword.Contains("abc123"));
        Assert.IsTrue(withPassword.Contains("password=***"));

        var withBearer = AuditLogRules.SanitizeSummary("Authorization Bearer topSecretToken");
        Assert.IsNotNull(withBearer);
        Assert.IsFalse(withBearer.Contains("topSecretToken"));
        Assert.IsTrue(withBearer.Contains("Bearer ***"));

        var withJwt = AuditLogRules.SanitizeSummary(
            "token eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.signature");
        Assert.IsNotNull(withJwt);
        Assert.IsFalse(withJwt.Contains("eyJhbGciOiJIUzI1NiJ9"));

        var withConnectionString = AuditLogRules.SanitizeSummary(
            "Server=localhost;Database=CityRelay;User Id=sa;Password=pwd");
        Assert.IsNotNull(withConnectionString);
        Assert.IsFalse(withConnectionString.Contains("localhost"));
        Assert.IsFalse(withConnectionString.Contains("Password=pwd"));

        var withPrivateKey = AuditLogRules.SanitizeSummary(
            "-----BEGIN RSA PRIVATE KEY-----abc");
        Assert.IsNotNull(withPrivateKey);
        Assert.IsFalse(withPrivateKey.Contains("BEGIN RSA PRIVATE KEY"));
    }

    [TestMethod]
    public void SanitizeSummary_ShouldNormalizeLinesAndTruncate()
    {
        var multiline = AuditLogRules.SanitizeSummary("第一行\r\n第二行\n第三行");
        Assert.AreEqual("第一行 第二行 第三行", multiline);

        Assert.AreEqual("普通操作摘要", AuditLogRules.SanitizeSummary(" 普通操作摘要 "));

        var longSummary = new string('字', 1200);
        var sanitized = AuditLogRules.SanitizeSummary(longSummary);
        Assert.IsNotNull(sanitized);
        Assert.AreEqual(AuditLogRules.ActionSummaryMaxLength, sanitized.Length);
    }
}
