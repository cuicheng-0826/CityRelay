using CityRelay.Application.Auth;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Auth;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Auth;

/// <summary>
/// 后台管理专用登录（POST /api/auth/admin/login 对应服务）集成测试。
/// </summary>
[TestClass]
public sealed class AdminLoginIntegrationTests
{
    private const string Scope = "CITYRELAY_WEB";
    private const string Password = "Secret123";

    private static AuthService CreateService(CityRelayDbContext dbContext)
    {
        var options = Options.Create(new SecurityOptions());
        var crypto = new SecurityCryptoService(options);
        var issuer = new UserSessionIssuer(crypto, options);
        return new AuthService(dbContext, crypto, issuer);
    }

    private static async Task<long> RegisterUserAsync(
        AuthService service,
        string phone,
        string nickname)
    {
        var response = await service.RegisterAsync(new RegisterRequest(
            "PHONE",
            Scope,
            phone,
            nickname,
            Password));

        return response.UserId;
    }

    [TestMethod]
    public async Task AdminLogin_ShouldSucceed_ForPlatformAdminAndAuditor()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RegisterUserAsync(service, "13900000001", "平台管理员");
        await RbacTestHelper.AssignRoleAsync(dbContext, adminId, PlatformRoleCodes.PlatformAdmin);

        var adminLogin = await service.AdminLoginAsync(
            new LoginRequest("PHONE", Scope, "13900000001", Password));

        Assert.AreEqual(adminId, adminLogin.UserId);
        Assert.IsFalse(string.IsNullOrWhiteSpace(adminLogin.AccessToken));
        Assert.IsFalse(string.IsNullOrWhiteSpace(adminLogin.RefreshToken));

        var auditorId = await RegisterUserAsync(service, "13900000002", "平台审核员");
        await RbacTestHelper.AssignRoleAsync(dbContext, auditorId, PlatformRoleCodes.PlatformAuditor);

        var auditorLogin = await service.AdminLoginAsync(
            new LoginRequest("PHONE", Scope, "13900000002", Password));

        Assert.AreEqual(auditorId, auditorLogin.UserId);
        Assert.IsFalse(string.IsNullOrWhiteSpace(auditorLogin.AccessToken));
    }

    [TestMethod]
    public async Task AdminLogin_ShouldReject_UserWithoutAdminPermission()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var userId = await RegisterUserAsync(service, "13900000003", "普通用户");

        var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(() =>
            service.AdminLoginAsync(new LoginRequest("PHONE", Scope, "13900000003", Password)));

        Assert.AreEqual("当前账号不具备后台管理权限，无法登录后台。", exception.Message);

        // 无后台权限不影响普通登录入口。
        var normalLogin = await service.LoginAsync(
            new LoginRequest("PHONE", Scope, "13900000003", Password));
        Assert.AreEqual(userId, normalLogin.UserId);
    }

    [TestMethod]
    public async Task AdminLogin_ShouldReject_UnknownIdentityAndDisabledAccount()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.AdminLoginAsync(new LoginRequest("PHONE", Scope, "13900000099", Password)));

        var userId = await RegisterUserAsync(service, "13900000004", "被禁用管理员");
        await RbacTestHelper.AssignRoleAsync(dbContext, userId, PlatformRoleCodes.PlatformAdmin);

        await dbContext.Users
            .Where(x => x.Id == userId)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(x => x.UserStatus, UserStatus.Disabled));
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.AdminLoginAsync(new LoginRequest("PHONE", Scope, "13900000004", Password)));
    }

    [TestMethod]
    public async Task AdminLogin_ShouldReject_WhenAdminRoleDisabled()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var userId = await RegisterUserAsync(service, "13900000005", "禁用角色管理员");
        await RbacTestHelper.AssignRoleAsync(dbContext, userId, PlatformRoleCodes.PlatformAdmin);

        await dbContext.Roles
            .Where(x => x.RoleCode == PlatformRoleCodes.PlatformAdmin)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(x => x.IsEnabled, BackendRoleStatus.Disabled));
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(() =>
            service.AdminLoginAsync(new LoginRequest("PHONE", Scope, "13900000005", Password)));
    }

    [TestMethod]
    public async Task AdminLogin_ShouldReject_WhenPermissionsDisabled()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var userId = await RegisterUserAsync(service, "13900000006", "禁用权限管理员");
        await RbacTestHelper.AssignRoleAsync(dbContext, userId, PlatformRoleCodes.PlatformAdmin);

        // 平台管理员持有全部默认权限，需全部禁用后才无任何有效权限。
        await dbContext.Permissions
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsEnabled, false));
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(() =>
            service.AdminLoginAsync(new LoginRequest("PHONE", Scope, "13900000006", Password)));
    }

    [TestMethod]
    public async Task AdminLogin_ShouldReject_WhenPasswordWrong()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var adminId = await RegisterUserAsync(service, "13900000007", "密码错误管理员");
        await RbacTestHelper.AssignRoleAsync(dbContext, adminId, PlatformRoleCodes.PlatformAdmin);

        var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.AdminLoginAsync(
                new LoginRequest("PHONE", Scope, "13900000007", "WrongPassword")));

        Assert.AreEqual("登录账号或密码错误。", exception.Message);
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
