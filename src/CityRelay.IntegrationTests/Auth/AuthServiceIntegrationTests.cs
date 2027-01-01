using CityRelay.Application.Auth;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Auth;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using CityRelay.Domain.Enums;

namespace CityRelay.IntegrationTests.Auth;

[TestClass]
public sealed class AuthServiceIntegrationTests
{
    private static AuthService CreateService(CityRelayDbContext dbContext)
    {
        var options = Options.Create(new SecurityOptions());
        var crypto = new SecurityCryptoService(options);
        var issuer = new UserSessionIssuer(crypto, options);
        return new AuthService(dbContext, crypto, issuer);
    }

    [TestMethod]
    public async Task Register_Login_Refresh_ReplayProtection_And_Logout_ShouldWork()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        // 1. 注册
        var reg = await service.RegisterAsync(new RegisterRequest(
            "PHONE",
            "APP",
            "13800138000",
            "货主张三",
            Password));

        Assert.IsTrue(reg.UserId > 0);
        Assert.IsFalse(string.IsNullOrWhiteSpace(reg.AccessToken));
        Assert.IsFalse(string.IsNullOrWhiteSpace(reg.RefreshToken));

        // 2. 重复身份注册被拦截
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.RegisterAsync(new RegisterRequest(
                "PHONE",
                "APP",
                "13800138000",
                "重复用户",
                Password)));

        // 3. 登录
        var login = await service.LoginAsync(new LoginRequest(
            "PHONE",
            "APP",
            "13800138000",
            Password));
        Assert.AreEqual(reg.UserId, login.UserId);

        // 4. Refresh Token 轮换
        var refreshed = await service.RefreshAsync(new RefreshTokenRequest(login.RefreshToken));
        Assert.AreNotEqual(login.RefreshToken, refreshed.RefreshToken);

        // 5. 旧 Token 重放被拒绝
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.RefreshAsync(new RefreshTokenRequest(login.RefreshToken)));

        // 6. 单会话退出后不可再刷新
        await service.LogoutAsync(new LogoutRequest(reg.UserId, refreshed.RefreshToken));
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.RefreshAsync(new RefreshTokenRequest(refreshed.RefreshToken)));

        // 7. 禁用账户不可登录
        var user = await dbContext.Users.SingleAsync(x => x.Id == reg.UserId);
        user.UserStatus = UserStatus.Disabled;
        await dbContext.SaveChangesAsync();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.LoginAsync(new LoginRequest("PHONE", "APP", "13800138000", Password)));
    }

    private const string Password = "Secret123";

    [TestMethod]
    public async Task Register_ShouldStorePasswordHash_NotPlaintext()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var reg = await service.RegisterAsync(new RegisterRequest(
            "PHONE",
            "APP",
            "13800138001",
            "货主李四",
            Password));

        var user = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == reg.UserId);

        Assert.IsNotNull(user.PasswordHash);
        Assert.AreEqual(PasswordHasher.HashLength, user.PasswordHash.Length);
        // 摘要中不包含密码明文。
        Assert.IsFalse(System.Text.Encoding.UTF8.GetString(user.PasswordHash).Contains(Password));
        Assert.IsTrue(PasswordHasher.Verify(Password, user.PasswordHash));
        Assert.IsFalse(PasswordHasher.Verify("Other123", user.PasswordHash));
    }

    [TestMethod]
    public async Task Register_WhenPasswordInvalid_ShouldBeRejected()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.RegisterAsync(new RegisterRequest(
                "PHONE", "APP", "13800138002", "空密码用户", "")));

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.RegisterAsync(new RegisterRequest(
                "PHONE", "APP", "13800138003", "短密码用户", "12345")));

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.RegisterAsync(new RegisterRequest(
                "PHONE", "APP", "13800138004", "超长密码用户", new string('a', 65))));

        // 校验失败不创建用户。
        Assert.AreEqual(0, await dbContext.Users.CountAsync());
    }

    [TestMethod]
    public async Task Login_WhenPasswordWrongOrMissing_ShouldBeRejected()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        await service.RegisterAsync(new RegisterRequest(
            "PHONE", "APP", "13800138005", "密码校验用户", Password));

        var wrong = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.LoginAsync(new LoginRequest("PHONE", "APP", "13800138005", "Wrong123")));
        Assert.AreEqual("登录账号或密码错误。", wrong.Message);

        var missing = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.LoginAsync(new LoginRequest("PHONE", "APP", "13800138005", "")));
        Assert.AreEqual("请输入登录密码。", missing.Message);

        // 未设置密码的存量账号不能用任意密码登录。
        var legacyUser = new CityRelay.Domain.Entities.Users.User
        {
            UserNo = Guid.NewGuid().ToString("N"),
            Nickname = "无密码存量账号",
            UserStatus = UserStatus.Normal,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        dbContext.Users.Add(legacyUser);
        await dbContext.SaveChangesAsync();

        var legacyIdentity = new CityRelay.Domain.Entities.Users.UserIdentity
        {
            UserId = legacyUser.Id,
            ProviderCode = "PHONE",
            ProviderAppScope = "APP",
            IdentityValueHash = new SecurityCryptoService(Options.Create(new SecurityOptions()))
                .ComputeIdentityHmac("13800138006"),
            IsVerified = true,
            VerifiedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        dbContext.UserIdentities.Add(legacyIdentity);
        await dbContext.SaveChangesAsync();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.LoginAsync(new LoginRequest("PHONE", "APP", "13800138006", Password)));
    }
}
