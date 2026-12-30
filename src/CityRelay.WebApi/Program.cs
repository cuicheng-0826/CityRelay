using CityRelay.Application.Auth;
using CityRelay.Application.Vehicles;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Auth;
using CityRelay.Infrastructure.Services.Vehicles;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? Environment.GetEnvironmentVariable("CITYRELAY_TEST_SQLSERVER")
    ?? "Server=localhost,1433;Database=CityRelay;Trusted_Connection=True;TrustServerCertificate=True;";

builder.Services.AddDbContext<CityRelayDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.Configure<SecurityOptions>(
    builder.Configuration.GetSection(SecurityOptions.SectionName));
builder.Services.AddSingleton<SecurityCryptoService>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IDriverVehicleAuthorizationService, DriverVehicleAuthorizationService>();
builder.Services.AddScoped<IVehicleManagementService, VehicleManagementService>();
builder.Services.AddScoped<IVehicleCertificateService, VehicleCertificateService>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();
app.UseHttpsRedirection();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", application = "CityRelay.WebApi" }));
app.Run();

public partial class Program;
