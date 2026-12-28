using CityRelay.Domain.Entities.Drivers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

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
                "CK_DriverCertificates_AuditStatus",
                "[AuditStatus] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_DriverCertificates_ValidDateRange",
                "[ValidFrom] IS NULL OR [ValidTo] IS NULL " +
                "OR [ValidTo] >= [ValidFrom]");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.DriverId)
            .IsRequired();

        builder.Property(x => x.CertificateType)
            .IsRequired();

        builder.Property(x => x.CertificateNoCiphertext)
            .HasColumnType("varbinary(512)")
            .IsRequired();

        builder.Property(x => x.CertificateNoHash)
            .HasColumnType("binary(32)")
            .IsRequired();

        builder.Property(x => x.ValidFrom)
            .HasColumnType("date");

        builder.Property(x => x.ValidTo)
            .HasColumnType("date");

        builder.Property(x => x.IsCurrent)
            .IsRequired();

        builder.Property(x => x.AuditStatus)
            .HasDefaultValue((byte)1)
            .IsRequired();

        builder.Property(x => x.SubmittedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.AuditedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        // 同一司机、同一证件类型只能有一个当前版本。
        builder.HasIndex(x => new
        {
            x.DriverId,
            x.CertificateType
        })
            .IsUnique()
            .HasFilter("[IsCurrent] = 1")
            .HasDatabaseName(
                "UX_DriverCertificates_DriverId_CertificateType_Current");

        builder.HasIndex(x => new
        {
            x.DriverId,
            x.AuditStatus
        })
            .HasDatabaseName(
                "IX_DriverCertificates_DriverId_AuditStatus");

        builder.HasIndex(x => new
        {
            x.CertificateType,
            x.CertificateNoHash
        })
            .HasDatabaseName(
                "IX_DriverCertificates_Type_CertificateNoHash");

        builder.HasOne(x => x.Driver)
            .WithMany(x => x.Certificates)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}