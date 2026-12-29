using CityRelay.Domain.Entities.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityRelay.Infrastructure.Persistence.Configurations.Infrastructure;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs", table =>
        {
            table.HasCheckConstraint(
                "CK_AuditLogs_ActorType",
                "[ActorType] IN (1, 2, 3)");

            table.HasCheckConstraint(
                "CK_AuditLogs_Result",
                "[ActionResult] IN (1, 2)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.TraceId)
            .HasMaxLength(64)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.ActorUserId)
            .IsRequired(false);

        builder.Property(x => x.ActorType)
            .IsRequired();

        builder.Property(x => x.ModuleCode)
            .HasMaxLength(50)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.ActionCode)
            .HasMaxLength(100)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.ResourceType)
            .HasMaxLength(50)
            .IsUnicode(false);

        builder.Property(x => x.ResourceId)
            .HasMaxLength(64)
            .IsUnicode(false);

        builder.Property(x => x.ActionResult)
            .IsRequired();

        builder.Property(x => x.ClientIp)
            .HasMaxLength(45)
            .IsUnicode(false);

        builder.Property(x => x.UserAgent)
            .HasMaxLength(512);

        builder.Property(x => x.ActionSummary)
            .HasMaxLength(1000);

        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.HasIndex(x => x.TraceId)
            .HasDatabaseName("IX_AuditLogs_TraceId");

        builder.HasIndex(x => new
        {
            x.ActorUserId,
            x.CreatedAt
        })
            .HasDatabaseName("IX_AuditLogs_Actor_Time");

        builder.HasIndex(x => new
        {
            x.ModuleCode,
            x.ActionCode,
            x.CreatedAt
        })
            .HasDatabaseName("IX_AuditLogs_Module_Action_Time");

        builder.HasIndex(x => new
        {
            x.ResourceType,
            x.ResourceId,
            x.CreatedAt
        })
            .HasDatabaseName("IX_AuditLogs_Resource_Time");

        builder.HasOne(x => x.ActorUser)
            .WithMany()
            .HasForeignKey(x => x.ActorUserId)
            .HasConstraintName("FK_AuditLogs_Actor")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
