using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Vehicles;

public sealed class DriverVehicleConfiguration
    : IEntityTypeConfiguration<DriverVehicle>
{
    public void Configure(EntityTypeBuilder<DriverVehicle> builder)
    {
        builder.ToTable("DriverVehicles", table =>
        {
            table.HasCheckConstraint(
                "CK_DriverVehicles_AuthorizationType",
                "[AuthorizationType] IN (1, 2)");

            table.HasCheckConstraint(
                "CK_DriverVehicles_RevocationFields",
                "([AuthorizationStatus] = 1 " +
                "AND [RevokedAt] IS NULL " +
                "AND [RevokedByUserId] IS NULL) " +
                "OR " +
                "([AuthorizationStatus] = 2 " +
                "AND [RevokedAt] IS NOT NULL " +
                "AND [RevokedByUserId] IS NOT NULL)");

            table.HasCheckConstraint(
                "CK_DriverVehicles_AuthorizationDateRange",
                "[EndAt] IS NULL OR [EndAt] > [StartAt]");

            table.HasCheckConstraint(
                "CK_DriverVehicles_RevocationFields",
                "([RevokedAt] IS NULL AND [RevokedByUserId] IS NULL) " +
                "OR ([RevokedAt] IS NOT NULL AND [RevokedByUserId] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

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

        builder.Property(x => x.AuthorizedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.RevokedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.RevocationReason)
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        builder.HasIndex(x => new
        {
            x.DriverId,
            x.VehicleId
        })
            .HasDatabaseName("IX_DriverVehicles_DriverId_VehicleId");

        builder.HasIndex(x => new
        {
            x.VehicleId,
            x.AuthorizationStatus,
            x.StartAt,
            x.EndAt
        })
            .HasDatabaseName(
                "IX_DriverVehicles_VehicleId_Status_StartAt_EndAt");

        builder.HasIndex(x => x.AuthorizedByUserId)
            .HasDatabaseName("IX_DriverVehicles_AuthorizedByUserId");

        builder.HasIndex(x => x.RevokedByUserId)
            .HasDatabaseName("IX_DriverVehicles_RevokedByUserId");

        builder.HasOne(x => x.Driver)
            .WithMany(x => x.DriverVehicles)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.DriverVehicles)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.AuthorizedByUser)
            .WithMany()
            .HasForeignKey(x => x.AuthorizedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.RevokedByUser)
            .WithMany()
            .HasForeignKey(x => x.RevokedByUserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}