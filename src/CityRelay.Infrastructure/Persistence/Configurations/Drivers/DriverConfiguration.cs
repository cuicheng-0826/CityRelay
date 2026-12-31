using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Drivers;

public sealed class DriverConfiguration
    : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> builder)
    {
        builder.ToTable("Drivers", table =>
        {
            table.HasCheckConstraint(
                "CK_Drivers_Status",
                "[DriverStatus] IN (1, 2, 3)");

            table.HasCheckConstraint(
                "CK_Drivers_AuditStatus",
                "[AuditStatus] IN (1, 2, 3, 4)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.DriverNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.DriverName)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.DriverStatus)
            .HasDefaultValue(DriverStatus.Normal)
            .IsRequired();

        builder.Property(x => x.AuditStatus)
            .HasDefaultValue(DriverAuditStatus.NotSubmitted)
            .IsRequired();

        builder.Property(x => x.LastAuditRemark)
            .HasMaxLength(500);

        builder.Property(x => x.LastAuditedByUserId)
            .IsRequired(false);

        builder.Property(x => x.LastAuditedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        builder.HasAlternateKey(x => x.DriverNo)
            .HasName("UQ_Drivers_DriverNo");

        // 同一用户最多保留一份未注销司机档案；注销档案可作为历史保留多条。
        builder.HasIndex(x => x.UserId)
            .IsUnique()
            .HasFilter("[DriverStatus] <> 3")
            .HasDatabaseName("UX_Drivers_UserId_Active");

        builder.HasIndex(x => new
        {
            x.DriverStatus,
            x.AuditStatus
        })
            .HasDatabaseName(
                "IX_Drivers_Status_Audit");

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("FK_Drivers_Users")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.LastAuditedByUser)
            .WithMany()
            .HasForeignKey(x => x.LastAuditedByUserId)
            .HasConstraintName("FK_Drivers_Auditor")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(x => x.Certificates)
            .WithOne(x => x.Driver)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(x => x.AuditRecords)
            .WithOne(x => x.Driver)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}