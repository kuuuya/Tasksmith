using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tasksmith.Infrastructure.Outbox;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");

        builder.HasKey(m => m.Id);

        // 未処理メッセージのポーリング用
        builder.HasIndex(m => m.ProcessedAt);

        builder.Property(m => m.EventType)
            .IsRequired()
            .HasMaxLength(OutboxMessage.EventTypeMaxLength);

        builder.Property(m => m.Payload)
            .IsRequired();

        builder.Property(m => m.Error)
            .HasMaxLength(OutboxMessage.ErrorMaxLength);
    }
}
