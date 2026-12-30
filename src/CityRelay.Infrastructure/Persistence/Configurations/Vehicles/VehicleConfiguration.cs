using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Vehicles;

public sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("Vehicles", table =>
        {
            table.HasCheckConstraint(
                "CK_Vehicles_Type",
                "[VehicleType] IN (1, 2, 3, 4, 5, 6, 7, 8)");

            table.HasCheckConstraint(
                "CK_Vehicles_Status",
                "[VehicleStatus] IN (1, 2, 3)");

            table.HasCheckConstraint(
                "CK_Vehicles_AuditStatus",
                "[AuditStatus] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_Vehicles_Dimensions",
                "([VehicleLength] IS NULL OR [VehicleLength] > 0) AND ([LoadWeight] IS NULL OR [LoadWeight] > 0)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.VehicleNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.OwnerUserId)
            .IsRequired();

        builder.Property(x => x.PlateNumber)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.PlateNumberNormalized)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.VehicleType)
            .HasConversion<byte>()
            .IsRequired();

        builder.Property(x => x.VehicleLength)
            .HasColumnType("decimal(5,2)");

        builder.Property(x => x.LoadWeight)
            .HasColumnType("decimal(10,3)");

        builder.Property(x => x.VehicleStatus)
            .HasDefaultValue(VehicleStatus.Normal)
            .IsRequired();

        builder.Property(x => x.AuditStatus)
            .HasConversion<byte>()
            .HasDefaultValue(VehicleAuditStatus.NotSubmitted)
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

        builder.HasAlternateKey(x => x.VehicleNo)
            .HasName("UQ_Vehicles_VehicleNo");

        builder.HasIndex(x => x.PlateNumberNormalized)
            .IsUnique()
            .HasFilter("[VehicleStatus] <> 3")
            .HasDatabaseName("UX_Vehicles_Plate_Active");

        builder.HasIndex(x => new
        {
            x.OwnerUserId,
            x.VehicleStatus
        })
            .HasDatabaseName("IX_Vehicles_Owner_Status");

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .HasConstraintName("FK_Vehicles_Owner")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.LastAuditedByUser)
            .WithMany()
            .HasForeignKey(x => x.LastAuditedByUserId)
            .HasConstraintName("FK_Vehicles_Auditor")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
