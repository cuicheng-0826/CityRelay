using CityRelay.Domain.Entities.Deals;
using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Entities.Permissions;
using CityRelay.Domain.Entities.Quotations;
using CityRelay.Domain.Entities.Users;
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

    // DB06：货源管理
    public DbSet<Freight> Freights => Set<Freight>();
    public DbSet<FreightTarget> FreightTargets => Set<FreightTarget>();
    public DbSet<FreightAttachment> FreightAttachments
        => Set<FreightAttachment>();
    public DbSet<FreightAuditRecord> FreightAuditRecords
        => Set<FreightAuditRecord>();

    // DB07：报价管理
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<QuotationRecord> QuotationRecords
        => Set<QuotationRecord>();

    // DB08：撮合成交记录
    public DbSet<FreightDeal> FreightDeals => Set<FreightDeal>();
    public DbSet<FreightDealRecord> FreightDealRecords
        => Set<FreightDealRecord>();

    // DB13：系统基础设施
    public DbSet<FileRecord> FileRecords => Set<FileRecord>();
    public DbSet<SystemConfiguration> SystemConfigurations
        => Set<SystemConfiguration>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(CityRelayDbContext).Assembly);
    }
}