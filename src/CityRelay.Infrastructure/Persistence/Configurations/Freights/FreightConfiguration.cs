using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Freights;

public sealed class FreightConfiguration : IEntityTypeConfiguration<Freight>
{
    public void Configure(EntityTypeBuilder<Freight> builder)
    {
        builder.ToTable("Freights", table =>
        {
            table.HasCheckConstraint(
                "CK_Freights_LoadTimeType",
                "[LoadingTimeType] IN (1, 2, 3)");

            table.HasCheckConstraint(
                "CK_Freights_LoadTime",
                "([LoadingTimeType] = 1 AND [LoadingStartAt] IS NOT NULL AND [LoadingEndAt] IS NOT NULL AND [LoadingEndAt] >= [LoadingStartAt]) OR ([LoadingTimeType] IN (2, 3) AND [LoadingStartAt] IS NULL AND [LoadingEndAt] IS NULL)");

            table.HasCheckConstraint(
                "CK_Freights_Pricing",
                "([PricingType] IN (1, 3) AND [ExpectedPrice] > 0) OR ([PricingType] = 2 AND [ExpectedPrice] IS NULL)");

            table.HasCheckConstraint(
                "CK_Freights_Visibility",
                "[VisibilityType] IN (1, 2, 3)");

            table.HasCheckConstraint(
                "CK_Freights_Status",
                "[FreightStatus] IN (1, 2, 3, 4, 5, 6, 7)");

            table.HasCheckConstraint(
                "CK_Freights_AuditStatus",
                "[AuditStatus] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_Freights_Version",
                "[FreightVersion] >= 1");

            table.HasCheckConstraint(
                "CK_Freights_WeightPair",
                "([Weight] IS NULL AND [WeightUnit] IS NULL) OR ([Weight] > 0 AND [WeightUnit] IS NOT NULL)");

            table.HasCheckConstraint(
                "CK_Freights_VolumePair",
                "([Volume] IS NULL AND [VolumeUnit] IS NULL) OR ([Volume] > 0 AND [VolumeUnit] IS NOT NULL)");

            table.HasCheckConstraint(
                "CK_Freights_QuantityPair",
                "([Quantity] IS NULL AND [QuantityUnit] IS NULL) OR ([Quantity] > 0 AND [QuantityUnit] IS NOT NULL)");

            table.HasCheckConstraint(
                "CK_Freights_VehicleRequirements",
                "([RequiredVehicleType] IS NULL OR [RequiredVehicleType] IN (1, 2, 3, 4, 5, 6, 7, 8)) AND ([RequiredVehicleLength] IS NULL OR [RequiredVehicleLength] > 0) AND ([RequiredLoadWeight] IS NULL OR [RequiredLoadWeight] > 0)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.FreightNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.PublisherUserId)
            .IsRequired();

        builder.Property(x => x.FreightTitle)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.CargoName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.CargoDescription)
            .HasMaxLength(1000);

        builder.Property(x => x.Weight)
            .HasColumnType("decimal(10,3)");

        builder.Property(x => x.Volume)
            .HasColumnType("decimal(10,3)");

        builder.Property(x => x.Quantity)
            .HasColumnType("decimal(10,3)");

        builder.Property(x => x.OriginProvinceCode)
            .HasMaxLength(12)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.OriginCityCode)
            .HasMaxLength(12)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.OriginDistrictCode)
            .HasMaxLength(12)
            .IsUnicode(false);

        builder.Property(x => x.OriginAddressCiphertext)
            .HasColumnType("varbinary(1024)");

        builder.Property(x => x.DestinationProvinceCode)
            .HasMaxLength(12)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.DestinationCityCode)
            .HasMaxLength(12)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.DestinationDistrictCode)
            .HasMaxLength(12)
            .IsUnicode(false);

        builder.Property(x => x.DestinationAddressCiphertext)
            .HasColumnType("varbinary(1024)");

        builder.Property(x => x.LoadingContactName)
            .HasMaxLength(50);

        builder.Property(x => x.LoadingContactPhoneCiphertext)
            .HasColumnType("varbinary(512)");

        builder.Property(x => x.UnloadingContactName)
            .HasMaxLength(50);

        builder.Property(x => x.UnloadingContactPhoneCiphertext)
            .HasColumnType("varbinary(512)");

        builder.Property(x => x.LoadingTimeType)
            .HasConversion<byte>()
            .IsRequired();

        builder.Property(x => x.LoadingStartAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.LoadingEndAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.RequiredVehicleType)
            .HasConversion<byte?>();

        builder.Property(x => x.RequiredVehicleLength)
            .HasColumnType("decimal(5,2)");

        builder.Property(x => x.RequiredLoadWeight)
            .HasColumnType("decimal(10,3)");

        builder.Property(x => x.PricingType)
            .HasConversion<byte>()
            .IsRequired();

        builder.Property(x => x.ExpectedPrice)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.CurrencyCode)
            .HasColumnType("char(3)")
            .HasDefaultValue("CNY")
            .IsRequired();

        builder.Property(x => x.VisibilityType)
            .HasConversion<byte>()
            .HasDefaultValue(FreightVisibilityType.Public)
            .IsRequired();

        builder.Property(x => x.FreightStatus)
            .HasConversion<byte>()
            .HasDefaultValue(FreightStatus.Draft)
            .IsRequired();

        builder.Property(x => x.AuditStatus)
            .HasConversion<byte>()
            .HasDefaultValue(FreightAuditStatus.NotSubmitted)
            .IsRequired();

        builder.Property(x => x.FreightVersion)
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(x => x.LastAuditRemark)
            .HasMaxLength(500);

        builder.Property(x => x.LastAuditedByUserId)
            .IsRequired(false);

        builder.Property(x => x.LastAuditedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.PublishedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.ExpiresAt)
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

        builder.HasAlternateKey(x => x.FreightNo)
            .HasName("UQ_Freights_No");

        builder.HasAlternateKey(x => new
        {
            x.Id,
            x.PublisherUserId,
            x.FreightVersion
        })
            .HasName("UQ_Freights_DealMatch");

        builder.HasIndex(x => new
        {
            x.FreightStatus,
            x.AuditStatus,
            x.PublishedAt
        })
            .HasDatabaseName("IX_Freights_Status_Audit_Published");

        builder.HasIndex(x => new
        {
            x.PublisherUserId,
            x.CreatedAt
        })
            .HasDatabaseName("IX_Freights_Publisher_Created");

        builder.HasIndex(x => new
        {
            x.OriginProvinceCode,
            x.OriginCityCode,
            x.DestinationProvinceCode,
            x.DestinationCityCode,
            x.FreightStatus,
            x.AuditStatus
        })
            .HasDatabaseName("IX_Freights_Route_Status");

        builder.HasOne(x => x.Publisher)
            .WithMany()
            .HasForeignKey(x => x.PublisherUserId)
            .HasConstraintName("FK_Freights_Publisher")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.LastAuditedByUser)
            .WithMany()
            .HasForeignKey(x => x.LastAuditedByUserId)
            .HasConstraintName("FK_Freights_Auditor")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
