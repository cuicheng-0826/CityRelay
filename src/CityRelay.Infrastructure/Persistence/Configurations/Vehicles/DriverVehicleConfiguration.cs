using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Vehicles;

public sealed class DriverVehicleConfiguration : IEntityTypeConfiguration<DriverVehicle>
{
    public void Configure(EntityTypeBuilder<DriverVehicle> builder)
    {
        builder.ToTable("DriverVehicles", table =>
        {
            table.HasCheckConstraint(
                "CK_DriverVehicles_Type",
                "[AuthorizationType] IN (1, 2)");

            table.HasCheckConstraint(
                "CK_DriverVehicles_Status",
                "[AuthorizationStatus] IN (1, 2, 3)");

            table.HasCheckConstraint(
                "CK_DriverVehicles_Range",
                "[EndAt] IS NULL OR [EndAt] > [StartAt]");

            table.HasCheckConstraint(
                "CK_DriverVehicles_Revoked",
                "([AuthorizationStatus] = 2 AND [RevokedAt] IS NOT NULL) OR [AuthorizationStatus] <> 2");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.DriverId)
            .IsRequired();

        builder.Property(x => x.VehicleId)
            .IsRequired();

        builder.Property(x => x.AuthorizationType)
            .IsRequired();

        builder.Property(x => x.AuthorizationStatus)
            .HasConversion<byte>()
            .HasDefaultValue(DriverVehicleAuthorizationStatus.Active)
            .IsRequired();

        builder.Property(x => x.StartAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.EndAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.AuthorizedByUserId)
            .IsRequired(false);

        builder.Property(x => x.RevokedByUserId)
            .IsRequired(false);

        builder.Property(x => x.RevokedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.DriverId,
            x.VehicleId,
            x.AuthorizationStatus,
            x.StartAt,
            x.EndAt
        })
            .HasDatabaseName("IX_DriverVehicles_Driver_Vehicle_Status_Range");

        builder.HasOne(x => x.Driver)
            .WithMany(x => x.DriverVehicles)
            .HasForeignKey(x => x.DriverId)
            .HasConstraintName("FK_DriverVehicles_Driver")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.DriverVehicles)
            .HasForeignKey(x => x.VehicleId)
            .HasConstraintName("FK_DriverVehicles_Vehicle")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.AuthorizedByUser)
            .WithMany()
            .HasForeignKey(x => x.AuthorizedByUserId)
            .HasConstraintName("FK_DriverVehicles_AuthorizedBy")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.RevokedByUser)
            .WithMany()
            .HasForeignKey(x => x.RevokedByUserId)
            .HasConstraintName("FK_DriverVehicles_RevokedBy")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
