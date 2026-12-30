using CityRelay.Domain.Entities.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CityRelay.Domain.Enums;

namespace CityRelay.Infrastructure.Persistence.Configurations.Infrastructure;

public sealed class FileRecordConfiguration : IEntityTypeConfiguration<FileRecord>
{
    public void Configure(EntityTypeBuilder<FileRecord> builder)
    {
        builder.ToTable("FileRecords", table =>
        {
            table.HasCheckConstraint(
                "CK_FileRecords_Provider",
                "[StorageProvider] IN (1, 2)");

            table.HasCheckConstraint(
                "CK_FileRecords_Size",
                "[FileSize] > 0");

            table.HasCheckConstraint(
                "CK_FileRecords_Category",
                "[FileCategory] IN (1, 2, 3, 4, 5, 6, 7, 8, 9)");

            table.HasCheckConstraint(
                "CK_FileRecords_Status",
                "[FileStatus] IN (1, 2, 3)");

            table.HasCheckConstraint(
                "CK_FileRecords_DeletedAt",
                "([FileStatus] = 2 AND [DeletedAt] IS NOT NULL) OR ([FileStatus] <> 2 AND [DeletedAt] IS NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.FileNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.OriginalFileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.StoredFileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.StorageProvider)
            .IsRequired();

        builder.Property(x => x.StorageContainer)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.StoragePath)
            .HasMaxLength(400)
            .IsRequired();

        builder.Property(x => x.FileExtension)
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(x => x.ContentType)
            .HasMaxLength(150)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.FileSize)
            .IsRequired();

        builder.Property(x => x.FileHash)
            .HasColumnType("binary(32)");

        builder.Property(x => x.FileCategory)
            .IsRequired();

        builder.Property(x => x.FileStatus)
            .HasDefaultValue(FileStatus.Active)
            .IsRequired();

        builder.Property(x => x.UploadedByUserId)
            .IsRequired(false);

        builder.Property(x => x.UploadedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.Property(x => x.DeletedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        builder.HasAlternateKey(x => x.FileNo)
            .HasName("UQ_FileRecords_No");

        builder.HasAlternateKey(x => new
        {
            x.StorageProvider,
            x.StorageContainer,
            x.StoragePath
        })
            .HasName("UQ_FileRecords_StorageLocation");

        builder.HasIndex(x => new
        {
            x.UploadedByUserId,
            x.UploadedAt
        })
            .HasDatabaseName("IX_FileRecords_Uploader_Time");

        builder.HasIndex(x => new
        {
            x.FileCategory,
            x.FileStatus
        })
            .HasDatabaseName("IX_FileRecords_Category_Status");

        builder.HasOne(x => x.UploadedByUser)
            .WithMany()
            .HasForeignKey(x => x.UploadedByUserId)
            .HasConstraintName("FK_FileRecords_Uploader")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
