
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Data;

namespace CityRelay.IntegrationTests.Vehicles;

[TestClass]
[DoNotParallelize]
public class DriverVehicleDatabaseTests
{
    private static SqlServerTestDatabase? _database;

    [ClassInitialize]
    public static async Task ClassInitialize(
        TestContext context)
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            return;
        }

        _database =
            await SqlServerTestDatabase.CreateAsync();
    }

    [ClassCleanup]
    public static async Task ClassCleanup()
    {
        if (_database is not null)
        {
            await _database.DisposeAsync();
            _database = null;
        }
    }

    [TestMethod]
    public async Task EnsureCreated_ShouldCreateDriverVehicleTable()
    {
        var database = GetDatabase();

        var result = await ExecuteScalarAsync(
            database,
            """
            SELECT CASE
                WHEN OBJECT_ID(
                    N'dbo.DriverVehicles',
                    N'U') IS NOT NULL
                THEN 1
                ELSE 0
            END
            """);

        Assert.AreEqual(1, Convert.ToInt32(result));
    }

    [TestMethod]
    public async Task EnsureCreated_ShouldCreateAuthorizationDateRangeConstraint()
    {
        var database = GetDatabase();

        var result = await ExecuteScalarAsync(
            database,
            """
            SELECT COUNT(*)
            FROM sys.check_constraints
            WHERE name =
                N'CK_DriverVehicles_AuthorizationDateRange'
            """);

        Assert.AreEqual(1, Convert.ToInt32(result));
    }

    [TestMethod]
    public async Task EnsureCreated_ShouldCreateVehicleRelatedTables()
    {
        var database = GetDatabase();

        var result = await ExecuteScalarAsync(
            database,
            """
            SELECT COUNT(*)
            FROM sys.tables
            WHERE name IN
            (
                N'Vehicles',
                N'VehicleCertificates',
                N'DriverVehicles',
                N'VehicleAuditRecords'
            )
            """);

        Assert.AreEqual(4, Convert.ToInt32(result));
    }

    private static SqlServerTestDatabase GetDatabase()
    {
        if (_database is null)
        {
            Assert.Inconclusive(
                "未启用 SQL Server 集成测试。" +
                "请配置 CITYRELAY_TEST_SQLSERVER，" +
                "并设置 CITYRELAY_ALLOW_TEST_DATABASE_CREATION=1。");
        }

        return _database!;
    }

    private static async Task<object?> ExecuteScalarAsync(
        SqlServerTestDatabase database,
        string sql)
    {
        var connection =
            database.DbContext.Database.GetDbConnection();

        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        await using var command = connection.CreateCommand();

        command.CommandText = sql;

        return await command.ExecuteScalarAsync();
    }
}
