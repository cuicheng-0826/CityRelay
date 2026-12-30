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
        return new AuthService(dbContext, crypto, options);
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
            "货主张三"));

        Assert.IsTrue(reg.UserId > 0);
        Assert.IsFalse(string.IsNullOrWhiteSpace(reg.AccessToken));
        Assert.IsFalse(string.IsNullOrWhiteSpace(reg.RefreshToken));

        // 2. 重复身份注册被拦截
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.RegisterAsync(new RegisterRequest(
                "PHONE",
                "APP",
                "13800138000",
                "重复用户")));

        // 3. 登录
        var login = await service.LoginAsync(new LoginRequest(
            "PHONE",
            "APP",
            "13800138000"));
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
            service.LoginAsync(new LoginRequest("PHONE", "APP", "13800138000")));
    }
}
