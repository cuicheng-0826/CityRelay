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
                "CK_DriverAuditRecords_Action",
                "[AuditAction] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_DriverAuditRecords_Status",
                "([PreviousAuditStatus] IS NULL OR [PreviousAuditStatus] IN (1, 2, 3, 4)) AND [CurrentAuditStatus] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_DriverAuditRecords_Operator",
                "[OperatorType] IN (1, 2, 3)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.AuditRecordNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.DriverId)
            .IsRequired();

        builder.Property(x => x.AuditAction)
            .IsRequired();

        builder.Property(x => x.PreviousAuditStatus)
            .IsRequired(false);

        builder.Property(x => x.CurrentAuditStatus)
            .IsRequired();

        builder.Property(x => x.AuditRemark)
            .HasMaxLength(500);

        builder.Property(x => x.OperatorUserId)
            .IsRequired(false);

        builder.Property(x => x.OperatorType)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.HasAlternateKey(x => x.AuditRecordNo)
            .HasName("UQ_DriverAuditRecords_No");

        builder.HasOne(x => x.Driver)
            .WithMany(x => x.AuditRecords)
            .HasForeignKey(x => x.DriverId)
            .HasConstraintName("FK_DriverAuditRecords_Driver")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.OperatorUser)
            .WithMany()
            .HasForeignKey(x => x.OperatorUserId)
            .HasConstraintName("FK_DriverAuditRecords_Operator")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
