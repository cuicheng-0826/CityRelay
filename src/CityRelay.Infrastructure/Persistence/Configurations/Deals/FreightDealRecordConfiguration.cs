using CityRelay.Domain.Entities.Deals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Deals;

public sealed class FreightDealRecordConfiguration : IEntityTypeConfiguration<FreightDealRecord>
{
    public void Configure(EntityTypeBuilder<FreightDealRecord> builder)
    {
        builder.ToTable("FreightDealRecords", table =>
        {
            table.HasCheckConstraint(
                "CK_FreightDealRecords_Sequence",
                "[SequenceNumber] >= 1");

            table.HasCheckConstraint(
                "CK_FreightDealRecords_Action",
                "[ActionType] IN (1, 2, 3, 4, 5)");

            table.HasCheckConstraint(
                "CK_FreightDealRecords_Status",
                "([PreviousDealStatus] IS NULL OR [PreviousDealStatus] IN (1, 2, 3, 4)) AND [CurrentDealStatus] IN (1, 2, 3, 4)");

            table.HasCheckConstraint(
                "CK_FreightDealRecords_Operator",
                "[OperatorType] IN (1, 2, 3, 4)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.RecordNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.DealId)
            .IsRequired();

        builder.Property(x => x.SequenceNumber)
            .IsRequired();

        builder.Property(x => x.ActionType)
            .IsRequired();

        builder.Property(x => x.PreviousDealStatus)
            .IsRequired(false);

        builder.Property(x => x.CurrentDealStatus)
            .IsRequired();

        builder.Property(x => x.OperatorUserId)
            .IsRequired(false);

        builder.Property(x => x.OperatorType)
            .IsRequired();

        builder.Property(x => x.Reason)
            .HasMaxLength(500);

        builder.Property(x => x.Remark)
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.HasAlternateKey(x => x.RecordNo)
            .HasName("UQ_FreightDealRecords_No");

        builder.HasAlternateKey(x => new
        {
            x.DealId,
            x.SequenceNumber
        })
            .HasName("UQ_FreightDealRecords_Sequence");

        builder.HasIndex(x => new
        {
            x.DealId,
            x.CreatedAt
        })
            .HasDatabaseName("IX_FreightDealRecords_Deal_Time");

        builder.HasIndex(x => new
        {
            x.OperatorUserId,
            x.CreatedAt
        })
            .HasDatabaseName("IX_FreightDealRecords_Operator_Created");

        builder.HasOne(x => x.Deal)
            .WithMany(x => x.Records)
            .HasForeignKey(x => x.DealId)
            .HasConstraintName("FK_FreightDealRecords_Deal")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.OperatorUser)
            .WithMany()
            .HasForeignKey(x => x.OperatorUserId)
            .HasConstraintName("FK_FreightDealRecords_Operator")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
