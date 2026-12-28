using CityRelay.Domain.Entities.Drivers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Drivers;

public sealed class DriverAuditRecordConfiguration
    : IEntityTypeConfiguration<DriverAuditRecord>
{
    public void Configure(
        EntityTypeBuilder<DriverAuditRecord> builder)
    {
        builder.ToTable("DriverAuditRecords", table =>
        {
            table.HasCheckConstraint(
                "CK_DriverAuditRecords_AuditTargetType",
                "[AuditTargetType] IN (1, 2)");

            table.HasCheckConstraint(
                "CK_DriverAuditRecords_AuditStatus",
                "[AuditStatus] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_DriverAuditRecords_CertificateTarget",
                "([AuditTargetType] = 1 AND [DriverCertificateId] IS NULL) " +
                "OR ([AuditTargetType] = 2 AND [DriverCertificateId] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.DriverId)
            .IsRequired();

        builder.Property(x => x.AuditTargetType)
            .IsRequired();

        builder.Property(x => x.DriverCertificateId)
            .IsRequired(false);

        builder.Property(x => x.PreviousAuditStatus)
            .IsRequired(false);

        builder.Property(x => x.AuditStatus)
            .IsRequired();

        builder.Property(x => x.AuditRemark)
            .HasMaxLength(1000);

        builder.Property(x => x.AuditorUserId)
            .IsRequired();

        builder.Property(x => x.AuditedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.DriverId,
            x.AuditedAt
        })
            .HasDatabaseName(
                "IX_DriverAuditRecords_DriverId_AuditedAt");

        builder.HasIndex(x => x.DriverCertificateId)
            .HasDatabaseName(
                "IX_DriverAuditRecords_DriverCertificateId");

        builder.HasIndex(x => new
        {
            x.AuditorUserId,
            x.AuditedAt
        })
            .HasDatabaseName(
                "IX_DriverAuditRecords_AuditorUserId_AuditedAt");

        builder.HasOne(x => x.Driver)
            .WithMany(x => x.AuditRecords)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.DriverCertificate)
            .WithMany()
            .HasForeignKey(x => x.DriverCertificateId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Auditor)
            .WithMany()
            .HasForeignKey(x => x.AuditorUserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}