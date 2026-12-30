using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace CityRelay.IntegrationTests.WebApi;

/// <summary>
/// 基于独立测试数据库的 Web API 宿主。
/// </summary>
public sealed class CityRelayWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly SqlServerTestDatabase _database;

    public CityRelayWebApplicationFactory(SqlServerTestDatabase database)
    {
        _database = database;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    // 测试库连接串。DbContext 在首次创建时读取配置，
                    // 因此该覆盖在运行期生效。
                    ["ConnectionStrings:DefaultConnection"] =
                        _database.ConnectionString
                });
        });
    }
}
