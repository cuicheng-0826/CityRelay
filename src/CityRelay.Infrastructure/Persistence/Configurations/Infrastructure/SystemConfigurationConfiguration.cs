using CityRelay.Domain.Entities.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Infrastructure;

public sealed class SystemConfigurationConfiguration : IEntityTypeConfiguration<SystemConfiguration>
{
    public void Configure(EntityTypeBuilder<SystemConfiguration> builder)
    {
        builder.ToTable("SystemConfigurations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.ConfigKey)
            .HasMaxLength(100)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.ConfigValue)
            .HasMaxLength(2000);

        builder.Property(x => x.ConfigGroup)
            .HasMaxLength(50)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.ConfigDescription)
            .HasMaxLength(500);

        builder.Property(x => x.IsEnabled)
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.Property(x => x.UpdatedByUserId)
            .IsRequired(false);

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        builder.HasAlternateKey(x => x.ConfigKey)
            .HasName("UQ_SystemConfigurations_Key");

        builder.HasIndex(x => new
        {
            x.ConfigGroup,
            x.IsEnabled
        })
            .HasDatabaseName("IX_SystemConfigurations_Group_Enabled");

        builder.HasOne(x => x.UpdatedByUser)
            .WithMany()
            .HasForeignKey(x => x.UpdatedByUserId)
            .HasConstraintName("FK_SystemConfigurations_Updater")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
