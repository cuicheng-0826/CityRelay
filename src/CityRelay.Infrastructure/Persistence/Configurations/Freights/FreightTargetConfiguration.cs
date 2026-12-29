using CityRelay.Domain.Entities.Freights;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Freights;

public sealed class FreightTargetConfiguration : IEntityTypeConfiguration<FreightTarget>
{
    public void Configure(EntityTypeBuilder<FreightTarget> builder)
    {
        builder.ToTable("FreightTargets");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.FreightId)
            .IsRequired();

        builder.Property(x => x.TargetDriverId)
            .IsRequired();

        builder.Property(x => x.CreatedByUserId)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.HasAlternateKey(x => new
        {
            x.FreightId,
            x.TargetDriverId
        })
            .HasName("UQ_FreightTargets_Freight_Driver");

        builder.HasIndex(x => new
        {
            x.TargetDriverId,
            x.FreightId
        })
            .HasDatabaseName("IX_FreightTargets_Driver_Freight");

        builder.HasOne(x => x.Freight)
            .WithMany(x => x.Targets)
            .HasForeignKey(x => x.FreightId)
            .HasConstraintName("FK_FreightTargets_Freight")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.TargetDriver)
            .WithMany()
            .HasForeignKey(x => x.TargetDriverId)
            .HasConstraintName("FK_FreightTargets_Driver")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .HasConstraintName("FK_FreightTargets_Creator")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
