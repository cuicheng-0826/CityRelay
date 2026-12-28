using CityRelay.Application.Vehicles;
using CityRelay.Infrastructure.Services.Vehicles;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<
    IDriverVehicleAuthorizationService,
    DriverVehicleAuthorizationService>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();
app.UseHttpsRedirection();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", application = "CityRelay.WebApi" }));
app.Run();

public partial class Program;
