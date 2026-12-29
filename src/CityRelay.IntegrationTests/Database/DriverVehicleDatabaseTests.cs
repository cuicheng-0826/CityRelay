using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Database;

[TestClass]
public class DriverVehicleDatabaseTests
{
    private static SqlServerTestDatabase? _database;

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        string? connectionString =
            Environment.GetEnvironmentVariable("CITYRELAY_TEST_SQLSERVER");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "未配置 CITYRELAY_TEST_SQLSERVER。请检查 CityRelay.runsettings。");
        }

        string? allowCreation =
            Environment.GetEnvironmentVariable(
                "CITYRELAY_ALLOW_TEST_DATABASE_CREATION");

        if (!string.Equals(allowCreation, "1", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "未允许创建测试数据库。请将 CITYRELAY_ALLOW_TEST_DATABASE_CREATION 设置为 1。");
        }

        _database = SqlServerTestDatabase
            .CreateAsync()
            .GetAwaiter()
            .GetResult();
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
        _database?.DisposeAsync()
            .AsTask()
            .GetAwaiter()
            .GetResult();
    }

    private static SqlServerTestDatabase GetDatabase()
    {
        return _database
            ?? throw new InvalidOperationException(
                "SQL Server 测试数据库尚未初始化。");
    }

    // 保留当前已有的 [TestMethod] 测试方法
}