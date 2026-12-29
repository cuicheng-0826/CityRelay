using CityRelay.Domain.Entities.Freights;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Freights;

public sealed class FreightAuditRecordConfiguration : IEntityTypeConfiguration<FreightAuditRecord>
{
    public void Configure(EntityTypeBuilder<FreightAuditRecord> builder)
    {
        builder.ToTable("FreightAuditRecords", table =>
        {
            table.HasCheckConstraint(
                "CK_FreightAuditRecords_Version",
                "[FreightVersion] >= 1");

            table.HasCheckConstraint(
                "CK_FreightAuditRecords_Action",
                "[AuditAction] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_FreightAuditRecords_Status",
                "([PreviousAuditStatus] IS NULL OR [PreviousAuditStatus] IN (1, 2, 3, 4)) AND [CurrentAuditStatus] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_FreightAuditRecords_Operator",
                "[OperatorType] IN (1, 2, 3)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.AuditRecordNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.FreightId)
            .IsRequired();

        builder.Property(x => x.FreightVersion)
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
            .HasName("UQ_FreightAuditRecords_No");

        builder.HasIndex(x => new
        {
            x.FreightId,
            x.FreightVersion,
            x.CreatedAt
        })
            .HasDatabaseName("IX_FreightAuditRecords_Freight_Version_Time");

        builder.HasOne(x => x.Freight)
            .WithMany(x => x.AuditRecords)
            .HasForeignKey(x => x.FreightId)
            .HasConstraintName("FK_FreightAuditRecords_Freight")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.OperatorUser)
            .WithMany()
            .HasForeignKey(x => x.OperatorUserId)
            .HasConstraintName("FK_FreightAuditRecords_Operator")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
