using FableTodo.Domain.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FableTodo.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");

        builder.HasKey(n => n.Id);

        builder.HasIndex(n => new { n.RecipientUserId, n.CreatedAt });

        builder.Property(n => n.Message)
            .IsRequired()
            .HasMaxLength(Notification.MessageMaxLength);
    }
}
