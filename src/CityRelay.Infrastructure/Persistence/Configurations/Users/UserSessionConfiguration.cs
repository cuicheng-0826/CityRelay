using CityRelay.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Users;

public sealed class UserSessionConfiguration
    : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("UserSessions", table =>
        {
            table.HasCheckConstraint(
                "CK_UserSessions_ExpiresAt",
                "[ExpiresAt] > [CreatedAt]");

            table.HasCheckConstraint(
                "CK_UserSessions_ReplacedBySessionId",
                "[ReplacedBySessionId] IS NULL OR " +
                "[ReplacedBySessionId] <> [Id]");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.SessionNo)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.SessionFamilyId)
            .HasColumnType("uniqueidentifier")
            .IsRequired();

        builder.Property(x => x.RefreshTokenHash)
            .HasColumnType("binary(32)")
            .IsRequired();

        builder.Property(x => x.ExpiresAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.LastUsedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.RevokedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.ReplacedBySessionId)
            .IsRequired(false);

        builder.Property(x => x.ClientIp)
            .HasMaxLength(45);

        builder.Property(x => x.UserAgent)
            .HasMaxLength(512);

        builder.Property(x => x.DeviceName)
            .HasMaxLength(100);

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        builder.HasIndex(x => x.SessionNo)
            .IsUnique()
            .HasDatabaseName("UX_UserSessions_SessionNo");

        builder.HasIndex(x => x.RefreshTokenHash)
            .IsUnique()
            .HasDatabaseName("UX_UserSessions_RefreshTokenHash");

        builder.HasIndex(x => new
        {
            x.UserId,
            x.ExpiresAt
        })
            .HasDatabaseName("IX_UserSessions_UserId_ExpiresAt");

        builder.HasIndex(x => x.SessionFamilyId)
            .HasDatabaseName("IX_UserSessions_SessionFamilyId");

        // R3-01：一个旧会话最多只能被一个新会话替换。
        builder.HasIndex(x => x.ReplacedBySessionId)
            .IsUnique()
            .HasFilter("[ReplacedBySessionId] IS NOT NULL")
            .HasDatabaseName(
                "UX_UserSessions_ReplacedBySessionId");

        builder.HasOne(x => x.User)
            .WithMany(x => x.Sessions)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        // R3-01：会话替换关系，自关联外键。
        builder.HasOne(x => x.ReplacedBySession)
            .WithOne(x => x.ReplacesSession)
            .HasForeignKey<UserSession>(
                x => x.ReplacedBySessionId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}