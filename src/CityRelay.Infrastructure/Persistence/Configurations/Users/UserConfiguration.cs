using CityRelay.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CityRelay.Domain.Enums;

namespace CityRelay.Infrastructure.Persistence.Configurations.Users;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", table =>
        {
            table.HasCheckConstraint(
                "CK_Users_UserStatus",
                "[UserStatus] IN (1, 2, 3)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.UserNo)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.Nickname)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.AvatarFileId)
            .IsRequired(false);

        builder.Property(x => x.UserStatus)
            .HasDefaultValue(UserStatus.Normal)
            .IsRequired();

        // 登录密码摘要（PBKDF2-HMAC-SHA256，带盐），可空：历史账号在设置密码前为空。
        builder.Property(x => x.PasswordHash)
            .HasColumnType("varbinary(512)")
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.Property(x => x.LastLoginAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        builder.HasAlternateKey(x => x.UserNo)
            .HasName("UQ_Users_UserNo");

        builder.HasMany(x => x.Identities)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(x => x.Sessions)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<CityRelay.Domain.Entities.Infrastructure.FileRecord>()
            .WithMany()
            .HasForeignKey(x => x.AvatarFileId)
            .HasConstraintName("FK_Users_AvatarFile")
            .OnDelete(DeleteBehavior.NoAction);
    }
}