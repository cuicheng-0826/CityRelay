using CityRelay.Domain.Entities.Deals;
using CityRelay.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Deals;

public sealed class FreightDealConfiguration : IEntityTypeConfiguration<FreightDeal>
{
    public void Configure(EntityTypeBuilder<FreightDeal> builder)
    {
        builder.ToTable("FreightDeals", table =>
        {
            table.HasCheckConstraint(
                "CK_FreightDeals_Amount",
                "[DealAmount] > 0");

            table.HasCheckConstraint(
                "CK_FreightDeals_Version",
                "[FreightVersion] >= 1");

            table.HasCheckConstraint(
                "CK_FreightDeals_Status",
                "[DealStatus] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_FreightDeals_CloseFields",
                "([DealStatus] = 1 AND [CloseRequestedByUserId] IS NULL AND [CloseRequestedAt] IS NULL AND [CloseRequestReason] IS NULL AND [ClosedAt] IS NULL AND [ClosedByUserId] IS NULL AND [CloseReason] IS NULL) OR ([DealStatus] = 2 AND [CloseRequestedByUserId] IS NOT NULL AND [CloseRequestedAt] IS NOT NULL AND [CloseRequestReason] IS NOT NULL AND [ClosedAt] IS NULL AND [ClosedByUserId] IS NULL AND [CloseReason] IS NULL) OR ([DealStatus] IN (3, 4) AND [CloseRequestedByUserId] IS NULL AND [CloseRequestedAt] IS NULL AND [CloseRequestReason] IS NULL AND [ClosedAt] IS NOT NULL AND [ClosedByUserId] IS NOT NULL AND [CloseReason] IS NOT NULL)");

            table.HasCheckConstraint(
                "CK_FreightDeals_SnapshotType",
                "[VehicleTypeSnapshot] IN (1, 2, 3, 4, 5, 6, 7, 8)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.DealNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.FreightId)
            .IsRequired();

        builder.Property(x => x.QuotationId)
            .IsRequired();

        builder.Property(x => x.PublisherUserId)
            .IsRequired();

        builder.Property(x => x.DriverId)
            .IsRequired();

        builder.Property(x => x.VehicleId)
            .IsRequired();

        builder.Property(x => x.FreightVersion)
            .IsRequired();

        builder.Property(x => x.DealAmount)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(x => x.CurrencyCode)
            .HasColumnType("char(3)")
            .HasDefaultValue("CNY")
            .IsRequired();

        builder.Property(x => x.DealStatus)
            .HasConversion<byte>()
            .HasDefaultValue(FreightDealStatus.Active)
            .IsRequired();

        builder.Property(x => x.DealRemark)
            .HasMaxLength(500);

        builder.Property(x => x.AcceptedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.CloseRequestedByUserId)
            .IsRequired(false);

        builder.Property(x => x.CloseRequestedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.CloseRequestReason)
            .HasMaxLength(500);

        builder.Property(x => x.ClosedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.ClosedByUserId)
            .IsRequired(false);

        builder.Property(x => x.CloseReason)
            .HasMaxLength(500);

        builder.Property(x => x.FreightTitleSnapshot)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.CargoNameSnapshot)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.CargoDescriptionSnapshot)
            .HasMaxLength(1000);

        builder.Property(x => x.WeightSnapshot)
            .HasColumnType("decimal(10,3)");

        builder.Property(x => x.VolumeSnapshot)
            .HasColumnType("decimal(10,3)");

        builder.Property(x => x.QuantitySnapshot)
            .HasColumnType("decimal(10,3)");

        builder.Property(x => x.OriginProvinceCodeSnapshot)
            .HasMaxLength(12)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.OriginCityCodeSnapshot)
            .HasMaxLength(12)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.OriginDistrictCodeSnapshot)
            .HasMaxLength(12)
            .IsUnicode(false);

        builder.Property(x => x.OriginAddressCiphertextSnapshot)
            .HasColumnType("varbinary(1024)");

        builder.Property(x => x.DestinationProvinceCodeSnapshot)
            .HasMaxLength(12)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.DestinationCityCodeSnapshot)
            .HasMaxLength(12)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.DestinationDistrictCodeSnapshot)
            .HasMaxLength(12)
            .IsUnicode(false);

        builder.Property(x => x.DestinationAddressCiphertextSnapshot)
            .HasColumnType("varbinary(1024)");

        builder.Property(x => x.LoadingTimeTypeSnapshot)
            .HasConversion<byte>()
            .IsRequired();

        builder.Property(x => x.LoadingStartAtSnapshot)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.LoadingEndAtSnapshot)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.RequiredVehicleTypeSnapshot)
            .HasConversion<byte?>();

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

        builder.HasAlternateKey(x => x.DealNo)
            .HasName("UQ_FreightDeals_No");

        builder.HasAlternateKey(x => x.FreightId)
            .HasName("UQ_FreightDeals_Freight");

        builder.HasAlternateKey(x => x.QuotationId)
            .HasName("UQ_FreightDeals_Quotation");

        builder.HasIndex(x => new
        {
            x.PublisherUserId,
            x.CreatedAt
        })
            .HasDatabaseName("IX_FreightDeals_Publisher_Created");

        builder.HasIndex(x => new
        {
            x.DriverId,
            x.CreatedAt
        })
            .HasDatabaseName("IX_FreightDeals_Driver_Created");

        builder.HasIndex(x => new
        {
            x.VehicleId,
            x.CreatedAt
        })
            .HasDatabaseName("IX_FreightDeals_Vehicle_Created");

        builder.HasIndex(x => new
        {
            x.DealStatus,
            x.CreatedAt
        })
            .HasDatabaseName("IX_FreightDeals_Status_Created");

        builder.HasOne(x => x.Freight)
            .WithMany()
            .HasForeignKey(x => x.FreightId)
            .HasConstraintName("FK_FreightDeals_Freight")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Quotation)
            .WithMany()
            .HasForeignKey(x => x.QuotationId)
            .HasConstraintName("FK_FreightDeals_Quotation")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Publisher)
            .WithMany()
            .HasForeignKey(x => x.PublisherUserId)
            .HasConstraintName("FK_FreightDeals_Publisher")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Driver)
            .WithMany()
            .HasForeignKey(x => x.DriverId)
            .HasConstraintName("FK_FreightDeals_Driver")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Vehicle)
            .WithMany()
            .HasForeignKey(x => x.VehicleId)
            .HasConstraintName("FK_FreightDeals_Vehicle")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.CloseRequestedByUser)
            .WithMany()
            .HasForeignKey(x => x.CloseRequestedByUserId)
            .HasConstraintName("FK_FreightDeals_CloseRequester")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.ClosedByUser)
            .WithMany()
            .HasForeignKey(x => x.ClosedByUserId)
            .HasConstraintName("FK_FreightDeals_ClosedBy")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<CityRelay.Domain.Entities.Quotations.Quotation>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.QuotationId,
                x.FreightId,
                x.DriverId,
                x.VehicleId,
                x.FreightVersion
            })
            .HasPrincipalKey(q => new
            {
                q.Id,
                q.FreightId,
                q.DriverId,
                q.VehicleId,
                q.FreightVersion
            })
            .HasConstraintName("FK_FreightDeals_QuotationMatch")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<CityRelay.Domain.Entities.Freights.Freight>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.FreightId,
                x.PublisherUserId,
                x.FreightVersion
            })
            .HasPrincipalKey(f => new
            {
                f.Id,
                f.PublisherUserId,
                f.FreightVersion
            })
            .HasConstraintName("FK_FreightDeals_FreightPublisherVersion")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
