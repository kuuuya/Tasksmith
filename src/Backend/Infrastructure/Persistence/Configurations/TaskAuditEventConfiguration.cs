using FableTodo.Domain.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FableTodo.Infrastructure.Persistence.Configurations;

public sealed class TaskAuditEventConfiguration : IEntityTypeConfiguration<TaskAuditEvent>
{
    public void Configure(EntityTypeBuilder<TaskAuditEvent> builder)
    {
        builder.ToTable("TaskAuditEvents");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .ValueGeneratedOnAdd();

        // タスク単位の履歴取得と Undo (最新イベント参照) 用
        builder.HasIndex(a => new { a.TaskId, a.Id });

        builder.Property(a => a.EventType)
            .IsRequired()
            .HasMaxLength(TaskAuditEvent.EventTypeMaxLength);

        builder.Property(a => a.Payload)
            .IsRequired();
    }
}
