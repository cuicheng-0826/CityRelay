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
                "CK_UserIdentities_IdentityStatus",
                "[IdentityStatus] IN (1, 2)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.ProviderCode)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.ProviderAppScope)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.IdentityValueCiphertext)
            .HasColumnType("varbinary(512)")
            .IsRequired();

        builder.Property(x => x.IdentityLookupHash)
            .HasColumnType("binary(32)")
            .IsRequired();

        builder.Property(x => x.IdentityStatus)
            .HasDefaultValue((byte)1)
            .IsRequired();

        builder.Property(x => x.VerifiedAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.BoundAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.UnboundAt)
            .HasColumnType("datetime2(3)");

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        // 同一个提供方、同一个应用范围内，
        // 一个身份摘要只能绑定一个用户身份记录。
        builder.HasIndex(x => new
        {
            x.ProviderCode,
            x.ProviderAppScope,
            x.IdentityLookupHash
        })
            .IsUnique()
            .HasDatabaseName(
                "UX_UserIdentities_Provider_Scope_LookupHash");

        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_UserIdentities_UserId");

        builder.HasIndex(x => new
        {
            x.UserId,
            x.IdentityStatus
        })
            .HasDatabaseName(
                "IX_UserIdentities_UserId_IdentityStatus");

        builder.HasOne(x => x.User)
            .WithMany(x => x.Identities)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}