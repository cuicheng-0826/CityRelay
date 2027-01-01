using CityRelay.Application.Admin;
using CityRelay.Application.Audits;
using CityRelay.Application.Auth;
using CityRelay.Application.Common;
using CityRelay.Application.Configs;
using CityRelay.Application.Deals;
using CityRelay.Application.Drivers;
using CityRelay.Application.Files;
using CityRelay.Application.Freights;
using CityRelay.Application.Quotations;
using CityRelay.Application.Rbac;
using CityRelay.Application.Users;
using CityRelay.Application.Vehicles;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Admin;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Auth;
using CityRelay.Infrastructure.Services.Configs;
using CityRelay.Infrastructure.Services.Deals;
using CityRelay.Infrastructure.Services.Drivers;
using CityRelay.Infrastructure.Services.Files;
using CityRelay.Infrastructure.Services.Freights;
using CityRelay.Infrastructure.Services.Quotations;
using CityRelay.Infrastructure.Services.Rbac;
using CityRelay.Infrastructure.Services.Users;
using CityRelay.Infrastructure.Services.Vehicles;
using CityRelay.Infrastructure.Storage;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 连接串在 DbContext 首次创建时解析，
// 这样运行期配置覆盖（例如集成测试注入测试库连接串）能够生效。
builder.Services.AddDbContext<CityRelayDbContext>((serviceProvider, options) =>
{
    var configuration = serviceProvider
        .GetRequiredService<IConfiguration>();

    var connectionString =
        configuration.GetConnectionString("DefaultConnection")
        ?? Environment.GetEnvironmentVariable("CITYRELAY_TEST_SQLSERVER")
        ?? "Server=localhost,1433;Database=CityRelay;Trusted_Connection=True;TrustServerCertificate=True;";

    options.UseSqlServer(connectionString);
});

builder.Services.Configure<SecurityOptions>(
    builder.Configuration.GetSection(SecurityOptions.SectionName));
builder.Services.AddSingleton<SecurityCryptoService>();

// 安全配置校验：密钥必须来自环境变量或安全配置。
var securityOptions =
    builder.Configuration.GetSection(SecurityOptions.SectionName)
        .Get<SecurityOptions>() ?? new SecurityOptions();

SecurityOptionsValidator.Validate(securityOptions, builder.Environment);

// JWT Bearer 认证。
// 校验参数必须与 SecurityCryptoService.IssueAccessToken 的签发参数严格一致：
// 同一份 UTF-8 密钥字节、HS256 算法、相同签发方与接收方。
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.SaveToken = false;

        options.TokenValidationParameters =
            JwtTokenValidationFactory.Create(securityOptions);
    });

// 默认策略：除显式匿名接口外，全部接口都需要已认证用户。
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder(
            JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentUserContext>();
builder.Services.AddScoped<IRequestContext, HttpRequestContext>();

// 文件存储配置与审计写入器（DB13）。
var fileStorageOptions =
    builder.Configuration.GetSection(FileStorageOptions.SectionName)
        .Get<FileStorageOptions>() ?? new FileStorageOptions();
builder.Services.AddSingleton(fileStorageOptions);
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
builder.Services.AddScoped<AuditLogWriter>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<ISystemConfigurationService, SystemConfigurationService>();
builder.Services.AddScoped<SystemConfigurationReader>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IRbacService, RbacService>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<UserSessionIssuer>();
builder.Services.AddScoped<IWechatAuthService, WechatAuthService>();
builder.Services.AddHttpClient<IWechatApiClient, WechatApiClient>(client =>
{
    client.BaseAddress = new Uri("https://api.weixin.qq.com/");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddScoped<IDriverManagementService, DriverManagementService>();
builder.Services.AddScoped<IDriverAuditService, DriverAuditService>();
builder.Services.AddScoped<IDriverCertificateService, DriverCertificateService>();
builder.Services.AddScoped<IDriverQualificationService, DriverQualificationService>();
builder.Services.AddScoped<IDriverVehicleAuthorizationService, DriverVehicleAuthorizationService>();
builder.Services.AddScoped<IVehicleManagementService, VehicleManagementService>();
builder.Services.AddScoped<IVehicleCertificateService, VehicleCertificateService>();
builder.Services.AddScoped<IVehicleAuditService, VehicleAuditService>();
builder.Services.AddScoped<IFreightManagementService, FreightManagementService>();
builder.Services.AddScoped<IFreightAuditService, FreightAuditService>();
builder.Services.AddScoped<IFreightTargetService, FreightTargetService>();
builder.Services.AddScoped<IFreightAttachmentService, FreightAttachmentService>();
builder.Services.AddScoped<IFreightBrowseService, FreightBrowseService>();
builder.Services.AddScoped<QuotationRecordWriter>();
builder.Services.AddScoped<IQuotationManagementService, QuotationManagementService>();
builder.Services.AddScoped<IQuotationRecordService, QuotationRecordService>();
builder.Services.AddScoped<FreightDealWriter>();
builder.Services.AddScoped<IFreightDealService, FreightDealService>();
builder.Services.AddScoped<IAdminQueryService, AdminQueryService>();
builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddScoped<IAdminFreightService, AdminFreightService>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

// 启动时应用挂起的 EF Core 迁移（容器部署按需开启，默认关闭）。
// 由 Database:ApplyMigrationsOnStartup 控制；必须在 RBAC 种子之前执行，
// 否则种子写入的表可能尚不存在。迁移失败直接抛出，避免以不完整结构对外提供服务。
if (builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    using var migrationScope = app.Services.CreateScope();
    var migrationDbContext = migrationScope.ServiceProvider
        .GetRequiredService<CityRelayDbContext>();

    try
    {
        await migrationDbContext.Database.MigrateAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "应用数据库迁移失败，应用终止启动。");
        throw;
    }
}

// 后台角色与权限种子数据（RBAC）：幂等写入默认角色、权限与默认映射；
// 可选通过 Rbac__BootstrapAdminUserIds 指定首个平台管理员。
// 种子失败不阻止应用启动（例如数据库尚未就绪时），但会记录错误日志。
var bootstrapAdminUserIds = RbacSeeder.ParseUserIds(
    builder.Configuration[RbacSeeder.BootstrapAdminUserIdsConfigKey]);

using (var seedScope = app.Services.CreateScope())
{
    try
    {
        var seedDbContext = seedScope.ServiceProvider
            .GetRequiredService<CityRelayDbContext>();
        var seedRequestContext = seedScope.ServiceProvider
            .GetRequiredService<IRequestContext>();

        await RbacSeeder.SeedAsync(
            seedDbContext,
            seedRequestContext,
            bootstrapAdminUserIds);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "初始化后台角色与权限种子数据失败。");
    }
}

// 存量账号初始密码：为尚未设置密码的账号写入默认密码（仅首次，已有密码不覆盖）。
// 密码值可由 Security__DefaultUserPassword 覆盖，未配置时使用 123456（本地开发默认）。
using (var passwordSeedScope = app.Services.CreateScope())
{
    try
    {
        var seedDbContext = passwordSeedScope.ServiceProvider
            .GetRequiredService<CityRelayDbContext>();
        var configuredDefaultPassword =
            builder.Configuration[UserPasswordSeeder.DefaultPasswordConfigKey];

        var seededCount = await UserPasswordSeeder.SeedAsync(
            seedDbContext,
            configuredDefaultPassword);

        if (seededCount > 0)
        {
            app.Logger.LogInformation(
                "已为 {Count} 个未设置密码的存量账号初始化默认密码。",
                seededCount);
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "初始化存量账号默认密码失败。");
    }
}

app.UseHttpsRedirection();
app.UseAuthentication();

// 账户状态校验：禁用或注销的账户不得继续执行受保护业务操作。
app.UseMiddleware<AccountStatusMiddleware>();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", application = "CityRelay.WebApi" }))
    .AllowAnonymous();
app.Run();

public partial class Program;
