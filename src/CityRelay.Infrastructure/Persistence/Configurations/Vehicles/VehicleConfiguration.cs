using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Vehicles;

public sealed class VehicleConfiguration
    : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("Vehicles", table =>
        {
            table.HasCheckConstraint(
                "CK_Vehicles_VehicleType",
                $"[VehicleType] BETWEEN " +
                $"{DomainValidationLimits.MinimumVehicleTypeCode} AND " +
                $"{DomainValidationLimits.MaximumVehicleTypeCode}");
            table.HasCheckConstraint(
                "CK_Vehicles_IsCancelled",
                "[IsCancelled] IN (0, 1)");
            table.HasCheckConstraint(
                "CK_Vehicles_AuditStatus",
                "[AuditStatus] IN (1, 2, 3, 4)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.VehicleNo)
            .HasMaxLength(32)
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

        builder.Property(x => x.AuditStatus)
            .HasConversion<byte>()
            .HasDefaultValue(VehicleAuditStatus.NotSubmitted)
            .IsRequired();

        builder.Property(x => x.IsCancelled)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        builder.HasIndex(x => x.VehicleNo)
            .IsUnique()
            .HasDatabaseName("UX_Vehicles_VehicleNo");

        // 仅未注销车辆参与车牌唯一性约束。
        // 已注销车辆不再占用车牌号码。
        builder.HasIndex(x => x.PlateNumberNormalized)
            .IsUnique()
            .HasFilter("[IsCancelled] = 0")
            .HasDatabaseName("UX_Vehicles_PlateNumberNormalized_Active");

        builder.HasIndex(x => x.OwnerUserId)
            .HasDatabaseName("IX_Vehicles_OwnerUserId");

        builder.HasIndex(x => new
        {
            x.VehicleType,
            x.AuditStatus
        })
            .HasDatabaseName("IX_Vehicles_VehicleType_AuditStatus");

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(x => x.Certificates)
            .WithOne(x => x.Vehicle)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(x => x.DriverVehicles)
            .WithOne(x => x.Vehicle)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(x => x.AuditRecords)
            .WithOne(x => x.Vehicle)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}