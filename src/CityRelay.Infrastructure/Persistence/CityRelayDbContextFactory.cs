using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CityRelay.Infrastructure.Persistence;

/// <summary>
/// EF Core 设计时 DbContext 工厂，用于生成与执行 Migration。
/// </summary>
public sealed class CityRelayDbContextFactory
    : IDesignTimeDbContextFactory<CityRelayDbContext>
{
    public CityRelayDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("CITYRELAY_DESIGNTIME_CONNECTION")
            ?? Environment.GetEnvironmentVariable("CITYRELAY_TEST_SQLSERVER")
            ?? "Server=localhost,1433;Database=CityRelay_DesignTime;Trusted_Connection=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<CityRelayDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new CityRelayDbContext(optionsBuilder.Options);
    }
}
