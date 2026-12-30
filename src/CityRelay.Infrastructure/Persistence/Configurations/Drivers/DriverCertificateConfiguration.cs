using CityRelay.Domain.Entities.Drivers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CityRelay.Domain.Enums;

namespace CityRelay.Infrastructure.Persistence.Configurations.Drivers;

public sealed class DriverCertificateConfiguration
    : IEntityTypeConfiguration<DriverCertificate>
{
    public void Configure(
        EntityTypeBuilder<DriverCertificate> builder)
    {
        builder.ToTable("DriverCertificates", table =>
        {
            table.HasCheckConstraint(
                "CK_DriverCertificates_Type",
                "[CertificateType] IN (1, 2, 3)");

            table.HasCheckConstraint(
                "CK_DriverCertificates_Status",
                "[CertificateStatus] IN (1, 2, 3, 4, 5)");

            table.HasCheckConstraint(
                "CK_DriverCertificates_NumberPair",
                "([CertificateNumberCiphertext] IS NULL AND [CertificateNumberHash] IS NULL) OR ([CertificateNumberCiphertext] IS NOT NULL AND [CertificateNumberHash] IS NOT NULL)");

            table.HasCheckConstraint(
                "CK_DriverCertificates_Dates",
                "[IssueDate] IS NULL OR [ExpiryDate] IS NULL OR [ExpiryDate] >= [IssueDate]");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.CertificateNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.DriverId)
            .IsRequired();

        builder.Property(x => x.CertificateType)
            .IsRequired();

        builder.Property(x => x.CertificateNumberCiphertext)
            .HasColumnType("varbinary(512)")
            .IsRequired(false);

        builder.Property(x => x.CertificateNumberHash)
            .HasColumnType("binary(32)")
            .IsRequired(false);

        builder.Property(x => x.FrontFileId)
            .IsRequired(false);

        builder.Property(x => x.BackFileId)
            .IsRequired(false);

        builder.Property(x => x.IssueDate)
            .HasColumnType("date");

        builder.Property(x => x.ExpiryDate)
            .HasColumnType("date");

        builder.Property(x => x.IsCurrent)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.CertificateStatus)
            .HasDefaultValue(DriverCertificateStatus.NotSubmitted)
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
            .HasName("UQ_DriverCertificates_No");

        // 同一司机、同一证件类型只能有一个当前版本。
        builder.HasIndex(x => new
        {
            x.DriverId,
            x.CertificateType
        })
            .IsUnique()
            .HasFilter("[IsCurrent] = 1")
            .HasDatabaseName("UX_DriverCertificates_Current");

        builder.HasIndex(x => new
        {
            x.DriverId,
            x.CertificateType,
            x.CertificateStatus
        })
            .HasDatabaseName("IX_DriverCertificates_Driver_Type_Status");

        builder.HasOne(x => x.Driver)
            .WithMany(x => x.Certificates)
            .HasForeignKey(x => x.DriverId)
            .HasConstraintName("FK_DriverCertificates_Driver")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.AuditedByUser)
            .WithMany()
            .HasForeignKey(x => x.AuditedByUserId)
            .HasConstraintName("FK_DriverCertificates_Auditor")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<CityRelay.Domain.Entities.Infrastructure.FileRecord>()
            .WithMany()
            .HasForeignKey(x => x.FrontFileId)
            .HasConstraintName("FK_DriverCertificates_FrontFile")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<CityRelay.Domain.Entities.Infrastructure.FileRecord>()
            .WithMany()
            .HasForeignKey(x => x.BackFileId)
            .HasConstraintName("FK_DriverCertificates_BackFile")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
