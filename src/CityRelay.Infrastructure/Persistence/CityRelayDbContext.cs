using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Entities.Permissions;
using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Persistence;

public sealed class CityRelayDbContext : DbContext
{
    public CityRelayDbContext(
        DbContextOptions<CityRelayDbContext> options)
        : base(options)
    {
    }

    // DB01：用户与身份认证
    public DbSet<User> Users => Set<User>();
    public DbSet<UserIdentity> UserIdentities => Set<UserIdentity>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();

    // DB03：角色与权限
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    // DB04：司机管理
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<DriverCertificate> DriverCertificates
        => Set<DriverCertificate>();
    public DbSet<DriverAuditRecord> DriverAuditRecords
        => Set<DriverAuditRecord>();

    // DB05：车辆管理
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<VehicleCertificate> VehicleCertificates
        => Set<VehicleCertificate>();
    public DbSet<DriverVehicle> DriverVehicles
        => Set<DriverVehicle>();
    public DbSet<VehicleAuditRecord> VehicleAuditRecords
        => Set<VehicleAuditRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(CityRelayDbContext).Assembly);
    }
}