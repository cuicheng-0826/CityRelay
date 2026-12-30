
using CityRelay.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.IntegrationTests.Infrastructure;

/// <summary>
/// SQL Server 集成测试数据库。
/// 每次测试运行创建独立数据库，结束后自动删除。
/// </summary>
public sealed class SqlServerTestDatabase : IAsyncDisposable
{
    private readonly string _masterConnectionString;
    public string ConnectionString { get; }

    public string DatabaseName { get; }

    public CityRelayDbContext DbContext { get; }

    private SqlServerTestDatabase(
    string masterConnectionString,
    string databaseName,
    string connectionString,
    CityRelayDbContext dbContext)
    {
        _masterConnectionString = masterConnectionString;
        DatabaseName = databaseName;
        ConnectionString = connectionString;
        DbContext = dbContext;
    }

    public static bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CITYRELAY_TEST_SQLSERVER"))
        && Environment.GetEnvironmentVariable("CITYRELAY_ALLOW_TEST_DATABASE_CREATION") == "1";

    public static async Task<SqlServerTestDatabase> CreateAsync()
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "CITYRELAY_TEST_SQLSERVER");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "未配置 CITYRELAY_TEST_SQLSERVER。");
        }

        if (Environment.GetEnvironmentVariable(
                "CITYRELAY_ALLOW_TEST_DATABASE_CREATION") != "1")
        {
            throw new InvalidOperationException(
                "未显式允许创建测试数据库。");
        }

        var masterBuilder =
            new SqlConnectionStringBuilder(connectionString)
            {
                InitialCatalog = "master",
                ConnectTimeout = 15
            };

        var databaseName =
            $"CityRelay_IntegrationTests_{Guid.NewGuid():N}";

        var testBuilder =
            new SqlConnectionStringBuilder(connectionString)
            {
                InitialCatalog = databaseName,
                ConnectTimeout = 15
            };

        var options =
            new DbContextOptionsBuilder<CityRelayDbContext>()
                .UseSqlServer(testBuilder.ConnectionString)
                .Options;

        var dbContext = new CityRelayDbContext(options);

        try
        {
            // EnsureCreated 只用于本测试的独立数据库。
            // 它根据当前 EF Core Model 创建数据库结构。
            var created =
                await dbContext.Database.EnsureCreatedAsync();

            if (!created)
            {
                throw new InvalidOperationException(
                    "测试数据库未能按预期创建。");
            }

            return new SqlServerTestDatabase(
                masterBuilder.ConnectionString,
                databaseName,
                testBuilder.ConnectionString,
                dbContext);
        }
        catch
        {
            await dbContext.DisposeAsync();

            await DropDatabaseAsync(
                masterBuilder.ConnectionString,
                databaseName);

            throw;
        }
    }

    public CityRelayDbContext CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<CityRelayDbContext>()
                .UseSqlServer(ConnectionString)
                .Options;

        return new CityRelayDbContext(options);
    }

    public async ValueTask DisposeAsync()
    {
        await DbContext.DisposeAsync();

        await DropDatabaseAsync(
            _masterConnectionString,
            DatabaseName);
    }

    private static async Task DropDatabaseAsync(
        string masterConnectionString,
        string databaseName)
    {
        // 数据库名称由程序生成，仅包含固定前缀和 GUID。
        await using var connection =
            new SqlConnection(masterConnectionString);

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = $"""
            IF DB_ID(N'{databaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{databaseName}]
                SET SINGLE_USER WITH ROLLBACK IMMEDIATE;

                DROP DATABASE [{databaseName}];
            END
            """;

        await command.ExecuteNonQueryAsync();
    }
}
