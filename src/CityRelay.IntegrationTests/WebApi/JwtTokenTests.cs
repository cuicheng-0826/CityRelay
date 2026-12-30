using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CityRelay.Infrastructure.Security;
using CityRelay.WebApi.Infrastructure;
using Microsoft.IdentityModel.Tokens;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.WebApi;

/// <summary>
/// JWT 令牌签发与校验一致性测试。
/// </summary>
/// <remarks>
/// 校验端参数必须与 SecurityCryptoService.IssueAccessToken 的签发参数完全一致，
/// 否则接口层会出现“登录成功但所有受保护接口均 401”的故障。
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class JwtTokenTests
{
    private static SecurityOptions CreateOptions()
    {
        return new SecurityOptions
        {
            JwtSigningKey = "CityRelay-IntegrationTest-Jwt-Signing-Key!",
            JwtIssuer = "CityRelay.Test",
            JwtAudience = "CityRelay.Test.Clients",
            AccessTokenMinutes = 30
        };
    }

    private static SecurityCryptoService CreateCrypto(SecurityOptions options)
    {
        return new SecurityCryptoService(
            Microsoft.Extensions.Options.Options.Create(options));
    }

    private static ClaimsPrincipal Validate(
        string token,
        SecurityOptions options)
    {
        var handler = new JwtSecurityTokenHandler
        {
            // 与 Program.cs 中 options.MapInboundClaims = false 保持一致，
            // 保证 sub 声明名不被改写。
            MapInboundClaims = false
        };

        var principal = handler.ValidateToken(
            token,
            JwtTokenValidationFactory.Create(options),
            out _);

        return principal;
    }

    /// <summary>
    /// 断言令牌校验失败（任意 SecurityTokenException 派生类型）。
    /// </summary>
    private static void AssertRejected(string token, SecurityOptions options)
    {
        try
        {
            Validate(token, options);
        }
        catch (SecurityTokenException)
        {
            return;
        }

        Assert.Fail("令牌应被拒绝，但校验通过。");
    }

    /// <summary>
    /// 篡改签名：解码后翻转最后一个字节再重新编码。
    /// </summary>
    private static string TamperSignature(string token)
    {
        var parts = token.Split('.');

        var signature = Base64UrlDecode(parts[2]);
        signature[^1] = (byte)(signature[^1] ^ 0xFF);

        return $"{parts[0]}.{parts[1]}.{Base64UrlEncode(signature)}";
    }

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');

        padded += (value.Length % 4) switch
        {
            2 => "==",
            3 => "=",
            _ => string.Empty
        };

        return Convert.FromBase64String(padded);
    }

    private static string Base64UrlEncode(byte[] value)
    {
        return Convert.ToBase64String(value)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    [TestMethod]
    public void IssueAccessToken_ShouldBeAcceptedByValidationParameters()
    {
        var options = CreateOptions();
        var crypto = CreateCrypto(options);

        var (token, expiresAt) = crypto.IssueAccessToken(
            1234,
            "U20261230000000",
            "测试用户",
            DateTime.UtcNow);

        var principal = Validate(token, options);

        Assert.AreEqual(
            "1234",
            principal.FindFirst(CurrentUserContext.SubjectClaimType)?.Value);

        Assert.AreEqual(
            "U20261230000000",
            principal.FindFirst(CurrentUserContext.UserNoClaimType)?.Value);

        Assert.AreEqual(
            "测试用户",
            principal.FindFirst(CurrentUserContext.NicknameClaimType)?.Value);

        Assert.AreEqual(
            1234L,
            CurrentUserContext.TryGetUserId(principal) ?? 0L);

        Assert.IsTrue(expiresAt > DateTime.UtcNow);
    }

    [TestMethod]
    public void IssueAccessToken_WithTamperedSignature_ShouldBeRejected()
    {
        var options = CreateOptions();
        var crypto = CreateCrypto(options);

        var (token, _) = crypto.IssueAccessToken(
            1,
            "U1",
            "用户",
            DateTime.UtcNow);

        AssertRejected(TamperSignature(token), options);
    }

    [TestMethod]
    public void IssueAccessToken_WithDifferentSigningKey_ShouldBeRejected()
    {
        var options = CreateOptions();
        var crypto = CreateCrypto(options);

        var (token, _) = crypto.IssueAccessToken(
            1,
            "U1",
            "用户",
            DateTime.UtcNow);

        var otherOptions = CreateOptions();
        otherOptions.JwtSigningKey =
            "CityRelay-IntegrationTest-Other-Signing-Key!";

        AssertRejected(token, otherOptions);
    }

    [TestMethod]
    public void IssueAccessToken_WithDifferentIssuer_ShouldBeRejected()
    {
        var options = CreateOptions();
        var crypto = CreateCrypto(options);

        var (token, _) = crypto.IssueAccessToken(
            1,
            "U1",
            "用户",
            DateTime.UtcNow);

        var otherOptions = CreateOptions();
        otherOptions.JwtIssuer = "AnotherIssuer";

        AssertRejected(token, otherOptions);
    }

    [TestMethod]
    public void IssueAccessToken_WithDifferentAudience_ShouldBeRejected()
    {
        var options = CreateOptions();
        var crypto = CreateCrypto(options);

        var (token, _) = crypto.IssueAccessToken(
            1,
            "U1",
            "用户",
            DateTime.UtcNow);

        var otherOptions = CreateOptions();
        otherOptions.JwtAudience = "AnotherAudience";

        AssertRejected(token, otherOptions);
    }

    [TestMethod]
    public void IssueAccessToken_AfterExpiration_ShouldBeRejected()
    {
        var options = CreateOptions();
        options.AccessTokenMinutes = 1;

        var crypto = CreateCrypto(options);

        // 签发 10 分钟前的令牌，超过 1 分钟有效期。
        var (token, _) = crypto.IssueAccessToken(
            1,
            "U1",
            "用户",
            DateTime.UtcNow.AddMinutes(-10));

        AssertRejected(token, options);
    }

    [TestMethod]
    public void TryGetUserId_WithAnonymousPrincipal_ShouldReturnNull()
    {
        Assert.IsNull(CurrentUserContext.TryGetUserId(null));

        Assert.IsNull(
            CurrentUserContext.TryGetUserId(
                new ClaimsPrincipal(new ClaimsIdentity())));
    }

    [TestMethod]
    public void TryGetUserId_WithInvalidSubject_ShouldReturnNull()
    {
        var identity = new ClaimsIdentity();
        identity.AddClaim(
            new Claim(CurrentUserContext.SubjectClaimType, "not-a-number"));

        var principal = new ClaimsPrincipal(identity);

        Assert.IsNull(CurrentUserContext.TryGetUserId(principal));
    }
}
