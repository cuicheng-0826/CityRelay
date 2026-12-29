using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Vehicles;

public sealed class VehicleCertificateConfiguration
    : IEntityTypeConfiguration<VehicleCertificate>
{
    public void Configure(EntityTypeBuilder<VehicleCertificate> builder)
    {
        builder.ToTable("VehicleCertificates", table =>
        {
            table.HasCheckConstraint(
                "CK_VehicleCertificates_AuditStatus",
                "[AuditStatus] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_VehicleCertificates_CurrentMustBeApproved",
                "[IsCurrent] = 0 OR [AuditStatus] = 3");

            table.HasCheckConstraint(
                "CK_VehicleCertificates_ValidDateRange",
                "[ValidFrom] IS NULL OR [ValidTo] IS NULL " +
                "OR [ValidTo] >= [ValidFrom]");
        });

        builder.HasKey(x => x.Id);

        // 为审核记录提供 (VehicleId, Id) 复合引用目标。
        // 确保证件 ID 与所属车辆 ID 必须匹配。
        builder.HasAlternateKey(x => new
        {
            x.VehicleId,
            x.Id
        })
        .HasName("AK_VehicleCertificates_VehicleId_Id");

        builder.Property(x => x.Id)
            .UseIdentityColumn();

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
            .HasConversion<byte>()
            .HasDefaultValue(VehicleAuditStatus.NotSubmitted)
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

        builder.HasIndex(x => new
        {
            x.VehicleId,
            x.CertificateType
        })
            .IsUnique()
            .HasFilter("[IsCurrent] = 1")
            .HasDatabaseName(
                "UX_VehicleCertificates_VehicleId_CertificateType_Current");

        builder.HasIndex(x => new
        {
            x.VehicleId,
            x.AuditStatus
        })
            .HasDatabaseName(
                "IX_VehicleCertificates_VehicleId_AuditStatus");

        builder.HasIndex(x => new
        {
            x.CertificateType,
            x.CertificateNoHash
        })
            .HasDatabaseName(
                "IX_VehicleCertificates_Type_CertificateNoHash");

        builder.HasOne(x => x.Vehicle)
            .WithMany(x => x.Certificates)
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}