using CityRelay.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Users;

public sealed class UserIdentityConfiguration
    : IEntityTypeConfiguration<UserIdentity>
{
    public void Configure(EntityTypeBuilder<UserIdentity> builder)
    {
        builder.ToTable("UserIdentities", table =>
        {
            table.HasCheckConstraint(
                "CK_UserIdentities_Verified",
                "([IsVerified] = 0 AND [VerifiedAt] IS NULL) OR ([IsVerified] = 1 AND [VerifiedAt] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.ProviderCode)
            .HasMaxLength(32)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.ProviderAppScope)
            .HasMaxLength(64)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.IdentityValueCiphertext)
            .HasColumnType("varbinary(512)")
            .IsRequired(false);

        builder.Property(x => x.IdentityValueHash)
            .HasColumnType("binary(32)")
            .IsRequired();

        builder.Property(x => x.IsVerified)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.VerifiedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        // 同一个提供方、同一个应用范围内，
        // 一个身份摘要只能绑定一个用户身份记录。
        builder.HasAlternateKey(x => new
        {
            x.ProviderCode,
            x.ProviderAppScope,
            x.IdentityValueHash
        })
            .HasName("UQ_UserIdentities_ProviderScopeHash");

        builder.HasIndex(x => new
        {
            x.UserId,
            x.ProviderCode
        })
            .HasDatabaseName("IX_UserIdentities_UserId_ProviderCode");

        builder.HasOne(x => x.User)
            .WithMany(x => x.Identities)
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("FK_UserIdentities_Users")
            .OnDelete(DeleteBehavior.NoAction);
    }
}