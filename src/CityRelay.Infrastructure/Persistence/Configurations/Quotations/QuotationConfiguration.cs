using CityRelay.Domain.Entities.Quotations;
using CityRelay.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Quotations;

public sealed class QuotationConfiguration : IEntityTypeConfiguration<Quotation>
{
    public void Configure(EntityTypeBuilder<Quotation> builder)
    {
        builder.ToTable("Quotations", table =>
        {
            table.HasCheckConstraint(
                "CK_Quotations_Amount",
                "[QuotationAmount] > 0");

            table.HasCheckConstraint(
                "CK_Quotations_Version",
                "[FreightVersion] >= 1");

            table.HasCheckConstraint(
                "CK_Quotations_Round",
                "[NegotiationRound] >= 0");

            table.HasCheckConstraint(
                "CK_Quotations_Status",
                "[QuotationStatus] IN (1, 2, 3, 4, 5, 6, 7)");

            table.HasCheckConstraint(
                "CK_Quotations_Active",
                "([QuotationStatus] IN (1, 2) AND [IsActive] = 1) OR ([QuotationStatus] IN (3, 4, 5, 6, 7) AND [IsActive] = 0)");

            table.HasCheckConstraint(
                "CK_Quotations_VehicleSnapshot",
                "[VehicleTypeSnapshot] IN (1, 2, 3, 4, 5, 6, 7, 8) AND ([VehicleLengthSnapshot] IS NULL OR [VehicleLengthSnapshot] > 0) AND ([VehicleLoadWeightSnapshot] IS NULL OR [VehicleLoadWeightSnapshot] > 0)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.QuotationNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.FreightId)
            .IsRequired();

        builder.Property(x => x.DriverId)
            .IsRequired();

        builder.Property(x => x.VehicleId)
            .IsRequired();

        builder.Property(x => x.FreightVersion)
            .IsRequired();

        builder.Property(x => x.QuotationAmount)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(x => x.CurrencyCode)
            .HasColumnType("char(3)")
            .HasDefaultValue("CNY")
            .IsRequired();

        builder.Property(x => x.QuotationRemark)
            .HasMaxLength(500);

        builder.Property(x => x.QuotationStatus)
            .HasConversion<byte>()
            .HasDefaultValue(QuotationStatus.PendingShipperConfirmation)
            .IsRequired();

        builder.Property(x => x.NegotiationRound)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.SubmittedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.Property(x => x.LastNegotiatedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.AcceptedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.RejectedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.WithdrawnAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.InvalidatedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.VehiclePlateNumberSnapshot)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.VehicleTypeSnapshot)
            .HasConversion<byte>()
            .IsRequired();

        builder.Property(x => x.VehicleLengthSnapshot)
            .HasColumnType("decimal(5,2)");

        builder.Property(x => x.VehicleLoadWeightSnapshot)
            .HasColumnType("decimal(10,3)");

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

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

        builder.HasAlternateKey(x => x.QuotationNo)
            .HasName("UQ_Quotations_No");

        builder.HasAlternateKey(x => new
        {
            x.Id,
            x.FreightId,
            x.DriverId,
            x.VehicleId,
            x.FreightVersion
        })
            .HasName("UQ_Quotations_DealMatch");

        builder.HasIndex(x => new
        {
            x.FreightId,
            x.DriverId
        })
            .IsUnique()
            .HasFilter("[IsActive] = 1")
            .HasDatabaseName("UX_Quotations_Active_Freight_Driver");

        builder.HasIndex(x => new
        {
            x.FreightId,
            x.QuotationStatus
        })
            .HasDatabaseName("IX_Quotations_Freight_Status");

        builder.HasIndex(x => new
        {
            x.DriverId,
            x.CreatedAt
        })
            .HasDatabaseName("IX_Quotations_Driver_Created");

        builder.HasIndex(x => x.VehicleId)
            .HasDatabaseName("IX_Quotations_Vehicle");

        builder.HasOne(x => x.Freight)
            .WithMany()
            .HasForeignKey(x => x.FreightId)
            .HasConstraintName("FK_Quotations_Freight")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Driver)
            .WithMany()
            .HasForeignKey(x => x.DriverId)
            .HasConstraintName("FK_Quotations_Driver")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Vehicle)
            .WithMany()
            .HasForeignKey(x => x.VehicleId)
            .HasConstraintName("FK_Quotations_Vehicle")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
