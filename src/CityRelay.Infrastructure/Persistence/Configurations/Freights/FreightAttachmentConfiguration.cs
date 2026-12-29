using CityRelay.Domain.Entities.Freights;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Freights;

public sealed class FreightAttachmentConfiguration : IEntityTypeConfiguration<FreightAttachment>
{
    public void Configure(EntityTypeBuilder<FreightAttachment> builder)
    {
        builder.ToTable("FreightAttachments", table =>
        {
            table.HasCheckConstraint(
                "CK_FreightAttachments_Type",
                "[AttachmentType] IN (1, 2)");

            table.HasCheckConstraint(
                "CK_FreightAttachments_Sort",
                "[SortOrder] >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.FreightId)
            .IsRequired();

        builder.Property(x => x.FileId)
            .IsRequired();

        builder.Property(x => x.AttachmentType)
            .IsRequired();

        builder.Property(x => x.SortOrder)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.HasAlternateKey(x => new
        {
            x.FreightId,
            x.FileId
        })
            .HasName("UQ_FreightAttachments_Freight_File");

        builder.HasIndex(x => new
        {
            x.FreightId,
            x.AttachmentType,
            x.SortOrder
        })
            .HasDatabaseName("IX_FreightAttachments_Freight_Type_Sort");

        builder.HasIndex(x => x.FileId)
            .HasDatabaseName("IX_FreightAttachments_FileId");

        builder.HasOne(x => x.Freight)
            .WithMany(x => x.Attachments)
            .HasForeignKey(x => x.FreightId)
            .HasConstraintName("FK_FreightAttachments_Freight")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.File)
            .WithMany()
            .HasForeignKey(x => x.FileId)
            .HasConstraintName("FK_FreightAttachments_File")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
