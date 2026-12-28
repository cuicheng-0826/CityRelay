using CityRelay.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Users;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", table =>
        {
            table.HasCheckConstraint(
                "CK_Users_AccountStatus",
                "[AccountStatus] IN (1, 2, 3)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.UserNo)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.Nickname)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.AvatarFileId)
            .IsRequired(false);

        builder.Property(x => x.AccountStatus)
            .HasDefaultValue((byte)1)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.LastLoginAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.LastLoginIp)
            .HasMaxLength(45);

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        builder.HasIndex(x => x.UserNo)
            .IsUnique()
            .HasDatabaseName("UX_Users_UserNo");

        builder.HasIndex(x => x.AccountStatus)
            .HasDatabaseName("IX_Users_AccountStatus");

        builder.HasMany(x => x.Identities)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(x => x.Sessions)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        // AvatarFileId -> FileRecords.Id
        // 等 DB13 FileRecords 映射完成后再添加外键。
    }
}