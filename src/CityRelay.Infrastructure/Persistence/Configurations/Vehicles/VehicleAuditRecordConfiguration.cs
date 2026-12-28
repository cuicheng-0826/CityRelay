using CityRelay.Domain.Entities.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Vehicles;

public sealed class VehicleAuditRecordConfiguration
    : IEntityTypeConfiguration<VehicleAuditRecord>
{
    public void Configure(EntityTypeBuilder<VehicleAuditRecord> builder)
    {
        builder.ToTable("VehicleAuditRecords", table =>
        {
            table.HasCheckConstraint(
                "CK_VehicleAuditRecords_AuditTargetType",
                "[AuditTargetType] IN (1, 2)");

            table.HasCheckConstraint(
                "CK_VehicleAuditRecords_AuditStatus",
                "[AuditStatus] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_VehicleAuditRecords_CertificateTarget",
                "([AuditTargetType] = 1 AND [VehicleCertificateId] IS NULL) " +
                "OR ([AuditTargetType] = 2 AND [VehicleCertificateId] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.AuditTargetType)
            .IsRequired();

        builder.Property(x => x.PreviousAuditStatus)
            .IsRequired(false);

        builder.Property(x => x.AuditStatus)
            .IsRequired();

        builder.Property(x => x.AuditRemark)
            .HasMaxLength(1000);

        builder.Property(x => x.AuditedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.VehicleId,
            x.AuditedAt
        })
            .HasDatabaseName(
                "IX_VehicleAuditRecords_VehicleId_AuditedAt");

        builder.HasIndex(x => x.VehicleCertificateId)
            .HasDatabaseName(
                "IX_VehicleAuditRecords_VehicleCertificateId");

        builder.HasIndex(x => new
        {
            x.AuditorUserId,
            x.AuditedAt
        })
            .HasDatabaseName(
                "IX_VehicleAuditRecords_AuditorUserId_AuditedAt");

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.AuditRecords)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.NoAction);
       
        builder.HasOne(x => x.VehicleCertificate)
            .WithMany()
            .HasForeignKey(x => new
            {
                x.VehicleId,
                x.VehicleCertificateId
            })
            .HasPrincipalKey(x => new
            {
                x.VehicleId,
                x.Id
            })
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Auditor)
            .WithMany()
            .HasForeignKey(x => x.AuditorUserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}