using Tasksmith.Domain.Activities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tasksmith.Infrastructure.Persistence.Configurations;

public sealed class ActivityLogConfiguration : IEntityTypeConfiguration<ActivityLog>
{
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        builder.ToTable("ActivityLogs");

        builder.HasKey(a => a.Id);

        builder.HasIndex(a => new { a.WorkspaceId, a.OccurredAt });

        builder.Property(a => a.Action)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(a => a.TaskTitle)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(a => a.OldStatus)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.NewStatus)
            .HasConversion<string>()
            .HasMaxLength(20);
    }
}
