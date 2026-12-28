using CityRelay.Domain.Entities.Permissions;
using CityRelay.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Persistence;

public sealed class LogisticsDbContext : DbContext
{
    public LogisticsDbContext(
        DbContextOptions<LogisticsDbContext> options)
        : base(options)
    {
    }

    // DB01：用户与身份认证
    public DbSet<User> Users => Set<User>();

    public DbSet<UserIdentity> UserIdentities
        => Set<UserIdentity>();

    public DbSet<UserSession> UserSessions
        => Set<UserSession>();

    // DB03：角色与权限
    public DbSet<Role> Roles => Set<Role>();

    public DbSet<Permission> Permissions
        => Set<Permission>();

    public DbSet<UserRole> UserRoles
        => Set<UserRole>();

    public DbSet<RolePermission> RolePermissions
        => Set<RolePermission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(LogisticsDbContext).Assembly);
    }
}