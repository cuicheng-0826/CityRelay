using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.WebApi;

/// <summary>
/// Web API 认证与授权管道集成测试。
/// </summary>
/// <remarks>
/// 验证 JWT Bearer 中间件确实接入管道：未认证请求返回 401，
/// 携带有效令牌可以访问受保护接口，账户被禁用后同一令牌立即失效。
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class JwtAuthenticationPipelineTests
{
    private const string Password = "Secret123";

    private static async Task<(HttpClient Client, string AccessToken, long UserId)>
        CreateClientAsync(CityRelayWebApplicationFactory factory)
    {
        var client = factory.CreateClient();

        var registerResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                providerCode = "PHONE",
                providerAppScope = "APP",
                identityValue = "13800138000",
                nickname = "管道测试用户",
                password = Password
            });

        Assert.AreEqual(
            HttpStatusCode.OK,
            registerResponse.StatusCode);

        using var document = JsonDocument.Parse(
            await registerResponse.Content.ReadAsStringAsync());

        var accessToken =
            document.RootElement.GetProperty("accessToken").GetString();

        var userId =
            document.RootElement.GetProperty("userId").GetInt64();

        Assert.IsFalse(string.IsNullOrWhiteSpace(accessToken));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        return (client, accessToken!, userId);
    }

    [TestMethod]
    public async Task ProtectedEndpoint_WithoutToken_ShouldReturnUnauthorized()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        await using var factory = new CityRelayWebApplicationFactory(testDb);

        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/users/me");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task HealthEndpoint_WithoutToken_ShouldBeAccessible()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        await using var factory = new CityRelayWebApplicationFactory(testDb);

        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task ProtectedEndpoint_WithValidToken_ShouldReturnProfile()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        await using var factory = new CityRelayWebApplicationFactory(testDb);

        var (client, _, userId) = await CreateClientAsync(factory);

        using (client)
        {
            var response = await client.GetAsync("/api/users/me");

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

            using var document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());

            Assert.AreEqual(
                userId,
                document.RootElement.GetProperty("id").GetInt64());

            Assert.AreEqual(
                "管道测试用户",
                document.RootElement.GetProperty("nickname").GetString());
        }
    }

    [TestMethod]
    public async Task ProtectedEndpoint_WithInvalidToken_ShouldReturnUnauthorized()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        await using var factory = new CityRelayWebApplicationFactory(testDb);

        using var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "not-a-valid-token");

        var response = await client.GetAsync("/api/users/me");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task ProtectedEndpoint_AfterAccountDisabled_ShouldReturnUnauthorized()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        await using var factory = new CityRelayWebApplicationFactory(testDb);

        var (client, _, userId) = await CreateClientAsync(factory);

        using (client)
        {
            // 先确认令牌可用。
            var before = await client.GetAsync("/api/users/me");
            Assert.AreEqual(HttpStatusCode.OK, before.StatusCode);

            await using var dbContext = testDb.CreateDbContext();

            var user = await dbContext.Users.SingleAsync(x => x.Id == userId);
            user.UserStatus = UserStatus.Disabled;

            await dbContext.SaveChangesAsync();

            // 禁用账户后，同一令牌必须立即失效。
            var after = await client.GetAsync("/api/users/me");

            Assert.AreEqual(
                HttpStatusCode.Unauthorized,
                after.StatusCode);
        }
    }

    [TestMethod]
    public async Task ProtectedEndpoint_AfterAccountDeactivated_ShouldReturnUnauthorized()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        await using var factory = new CityRelayWebApplicationFactory(testDb);

        var (client, _, userId) = await CreateClientAsync(factory);

        using (client)
        {
            var before = await client.GetAsync("/api/users/me");
            Assert.AreEqual(HttpStatusCode.OK, before.StatusCode);

            var deactivateResponse =
                await client.PostAsync("/api/users/me/deactivate", null);

            Assert.AreEqual(
                HttpStatusCode.NoContent,
                deactivateResponse.StatusCode);

            var after = await client.GetAsync("/api/users/me");

            Assert.AreEqual(
                HttpStatusCode.Unauthorized,
                after.StatusCode);

            // 注销后不能再登录。
            var loginResponse = await client.PostAsJsonAsync(
                "/api/auth/login",
                new
                {
                    providerCode = "PHONE",
                    providerAppScope = "APP",
                    identityValue = "13800138000",
                    password = Password
                });

            Assert.AreEqual(
                HttpStatusCode.BadRequest,
                loginResponse.StatusCode);
        }
    }
}
