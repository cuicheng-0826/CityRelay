using CityRelay.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Vehicles;

public sealed class VehicleCertificateConfiguration : IEntityTypeConfiguration<VehicleCertificate>
{
    public void Configure(EntityTypeBuilder<VehicleCertificate> builder)
    {
        builder.ToTable("VehicleCertificates", table =>
        {
            table.HasCheckConstraint(
                "CK_VehicleCertificates_Type",
                "[CertificateType] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_VehicleCertificates_Status",
                "[CertificateStatus] IN (1, 2, 3, 4, 5)");

            table.HasCheckConstraint(
                "CK_VehicleCertificates_NumberPair",
                "([CertificateNumberCiphertext] IS NULL AND [CertificateNumberHash] IS NULL) OR ([CertificateNumberCiphertext] IS NOT NULL AND [CertificateNumberHash] IS NOT NULL)");

            table.HasCheckConstraint(
                "CK_VehicleCertificates_Dates",
                "[IssueDate] IS NULL OR [ExpiryDate] IS NULL OR [ExpiryDate] >= [IssueDate]");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.CertificateNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.VehicleId)
            .IsRequired();

        builder.Property(x => x.CertificateType)
            .IsRequired();

        builder.Property(x => x.CertificateNumberCiphertext)
            .HasColumnType("varbinary(512)")
            .IsRequired(false);

        builder.Property(x => x.CertificateNumberHash)
            .HasColumnType("binary(32)")
            .IsRequired(false);

        builder.Property(x => x.FileId)
            .IsRequired(false);

        builder.Property(x => x.IssueDate)
            .HasColumnType("date");

        builder.Property(x => x.ExpiryDate)
            .HasColumnType("date");

        builder.Property(x => x.IsCurrent)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.CertificateStatus)
            .HasDefaultValue((byte)1)
            .IsRequired();

        builder.Property(x => x.AuditedByUserId)
            .IsRequired(false);

        builder.Property(x => x.AuditedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.AuditRemark)
            .HasMaxLength(500);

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

        builder.HasAlternateKey(x => x.CertificateNo)
            .HasName("UQ_VehicleCertificates_No");

        builder.HasIndex(x => new
        {
            x.VehicleId,
            x.CertificateType
        })
            .IsUnique()
            .HasFilter("[IsCurrent] = 1")
            .HasDatabaseName("UX_VehicleCertificates_Current");

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.Certificates)
            .HasForeignKey(x => x.VehicleId)
            .HasConstraintName("FK_VehicleCertificates_Vehicle")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.AuditedByUser)
            .WithMany()
            .HasForeignKey(x => x.AuditedByUserId)
            .HasConstraintName("FK_VehicleCertificates_Auditor")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<CityRelay.Domain.Entities.Infrastructure.FileRecord>()
            .WithMany()
            .HasForeignKey(x => x.FileId)
            .HasConstraintName("FK_VehicleCertificates_File")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
