using CityRelay.Application.Auth;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Auth;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Auth;

/// <summary>
/// 微信小程序登录（POST /api/auth/wechat/login 对应服务）集成测试。
/// 以 FakeWechatApiClient 模拟 jscode2session。
/// </summary>
[TestClass]
public sealed class WechatLoginTests
{
    private const string AppId = "wx-test-appid";
    private const string AppSecret = "wx-test-secret";

    private sealed class FakeWechatApiClient : IWechatApiClient
    {
        public WechatSessionResult Result { get; set; } =
            new(0, null, "openid-default", "session-key", null);

        public int CallCount { get; private set; }

        public Task<WechatSessionResult> CodeToSessionAsync(
            string code,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(Result);
        }
    }

    [TestMethod]
    public async Task FirstLogin_ShouldAutoRegister_AndReturnTokens()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var (service, dbContext, client) = CreateWith(testDb);
        client.Result = new WechatSessionResult(0, null, "openid-user-001", "sk", null);

        var response = await service.LoginAsync(new WechatLoginRequest(
            "jscode-001", "小程序货主"));

        Assert.IsTrue(response.UserId > 0);
        Assert.AreEqual("小程序货主", response.Nickname);
        Assert.IsFalse(string.IsNullOrWhiteSpace(response.AccessToken));
        Assert.IsFalse(string.IsNullOrWhiteSpace(response.RefreshToken));
        Assert.AreEqual(1, client.CallCount);

        var identity = await dbContext.UserIdentities.AsNoTracking()
            .SingleAsync(x => x.UserId == response.UserId);
        Assert.AreEqual("WECHAT", identity.ProviderCode);
        Assert.AreEqual("CITYRELAY_MINI", identity.ProviderAppScope);
        Assert.IsTrue(identity.IsVerified);

        var user = await dbContext.Users.AsNoTracking()
            .SingleAsync(x => x.Id == response.UserId);
        Assert.AreEqual(UserStatus.Normal, user.UserStatus);
        // 微信账户密码字段非空但不可用于密码登录。
        Assert.IsNotNull(user.PasswordHash);
        Assert.IsFalse(PasswordHasher.Verify(string.Empty, user.PasswordHash));
    }

    [TestMethod]
    public async Task SecondLogin_ShouldReturnSameUser()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var (service, dbContext, client) = CreateWith(testDb);
        client.Result = new WechatSessionResult(0, null, "openid-user-002", "sk", null);

        var first = await service.LoginAsync(new WechatLoginRequest("jscode-002"));
        var second = await service.LoginAsync(new WechatLoginRequest("jscode-002"));

        Assert.AreEqual(first.UserId, second.UserId);
        // 访问令牌为确定性 JWT（同秒签发内容相同），刷新令牌为随机值。
        Assert.AreNotEqual(first.RefreshToken, second.RefreshToken);
        Assert.AreEqual(2, client.CallCount);

        var users = await dbContext.Users.AsNoTracking()
            .Where(x => x.Id == first.UserId)
            .ToListAsync();
        Assert.AreEqual(1, users.Count);
    }

    [TestMethod]
    public async Task DefaultNickname_ShouldBeGenerated_WhenNicknameMissing()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var (service, _, _) = CreateWith(testDb);

        var response = await service.LoginAsync(new WechatLoginRequest("jscode-003"));

        Assert.IsTrue(response.Nickname.StartsWith("微信用户", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task WechatError_ShouldBeRejected()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var (service, dbContext, client) = CreateWith(testDb);
        client.Result = new WechatSessionResult(40029, "invalid code", null, null, null);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.LoginAsync(new WechatLoginRequest("bad-code")));

        Assert.AreEqual(0, await dbContext.Users.AsNoTracking().CountAsync());
    }

    [TestMethod]
    public async Task EmptyCode_And_MissingConfig_ShouldBeRejected()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var (service, _, _) = CreateWith(testDb);
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.LoginAsync(new WechatLoginRequest("")));

        var (unconfigured, _, unconfiguredClient) = CreateUnconfigured(testDb);
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            unconfigured.LoginAsync(new WechatLoginRequest("jscode-004")));
        Assert.AreEqual(0, unconfiguredClient.CallCount);
    }

    [TestMethod]
    public async Task DisabledAccount_ShouldBeRejected()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var (service, dbContext, client) = CreateWith(testDb);
        client.Result = new WechatSessionResult(0, null, "openid-user-005", "sk", null);

        var first = await service.LoginAsync(new WechatLoginRequest("jscode-005"));

        var user = await dbContext.Users.SingleAsync(x => x.Id == first.UserId);
        user.UserStatus = UserStatus.Disabled;
        await dbContext.SaveChangesAsync();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.LoginAsync(new WechatLoginRequest("jscode-005")));
    }

    private static (WechatAuthService, CityRelayDbContext, FakeWechatApiClient) CreateWith(
        SqlServerTestDatabase testDb,
        bool configured = true)
    {
        var securityOptions = new SecurityOptions();
        if (configured)
        {
            securityOptions.Wechat.AppId = AppId;
            securityOptions.Wechat.AppSecret = AppSecret;
        }

        var options = Options.Create(securityOptions);
        var crypto = new SecurityCryptoService(options);
        var issuer = new UserSessionIssuer(crypto, options);
        var client = new FakeWechatApiClient();
        var service = new WechatAuthService(
            testDb.DbContext, crypto, issuer, client, options);
        return (service, testDb.DbContext, client);
    }

    private static (WechatAuthService, CityRelayDbContext, FakeWechatApiClient) CreateUnconfigured(
        SqlServerTestDatabase testDb)
        => CreateWith(testDb, configured: false);
}
