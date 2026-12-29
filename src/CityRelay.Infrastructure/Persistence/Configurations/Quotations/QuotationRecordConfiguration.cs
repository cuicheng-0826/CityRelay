using CityRelay.Domain.Entities.Quotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Quotations;

public sealed class QuotationRecordConfiguration : IEntityTypeConfiguration<QuotationRecord>
{
    public void Configure(EntityTypeBuilder<QuotationRecord> builder)
    {
        builder.ToTable("QuotationRecords", table =>
        {
            table.HasCheckConstraint(
                "CK_QuotationRecords_Sequence",
                "[SequenceNumber] >= 1");

            table.HasCheckConstraint(
                "CK_QuotationRecords_Version",
                "[FreightVersion] >= 1");

            table.HasCheckConstraint(
                "CK_QuotationRecords_Action",
                "[ActionType] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10)");

            table.HasCheckConstraint(
                "CK_QuotationRecords_Operator",
                "[OperatorType] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_QuotationRecords_Amounts",
                "([PreviousAmount] IS NULL OR [PreviousAmount] > 0) AND ([CurrentAmount] IS NULL OR [CurrentAmount] > 0)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.RecordNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.QuotationId)
            .IsRequired();

        builder.Property(x => x.SequenceNumber)
            .IsRequired();

        builder.Property(x => x.FreightVersion)
            .IsRequired();

        builder.Property(x => x.ActionType)
            .HasConversion<byte>()
            .IsRequired();

        builder.Property(x => x.PreviousAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.CurrentAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.PreviousStatus)
            .IsRequired(false);

        builder.Property(x => x.CurrentStatus)
            .IsRequired(false);

        builder.Property(x => x.OperatorUserId)
            .IsRequired(false);

        builder.Property(x => x.OperatorType)
            .IsRequired();

        builder.Property(x => x.Remark)
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.HasAlternateKey(x => x.RecordNo)
            .HasName("UQ_QuotationRecords_No");

        builder.HasAlternateKey(x => new
        {
            x.QuotationId,
            x.SequenceNumber
        })
            .HasName("UQ_QuotationRecords_Sequence");

        builder.HasIndex(x => new
        {
            x.QuotationId,
            x.CreatedAt
        })
            .HasDatabaseName("IX_QuotationRecords_Quotation_Time");

        builder.HasIndex(x => new
        {
            x.OperatorUserId,
            x.CreatedAt
        })
            .HasDatabaseName("IX_QuotationRecords_Operator_Created");

        builder.HasOne(x => x.Quotation)
            .WithMany(x => x.Records)
            .HasForeignKey(x => x.QuotationId)
            .HasConstraintName("FK_QuotationRecords_Quotation")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.OperatorUser)
            .WithMany()
            .HasForeignKey(x => x.OperatorUserId)
            .HasConstraintName("FK_QuotationRecords_Operator")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
