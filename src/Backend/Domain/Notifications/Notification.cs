namespace FableTodo.Domain.Notifications;

public sealed class Notification
{
    public const int MessageMaxLength = 500;

    public Guid Id { get; private set; }
    public Guid RecipientUserId { get; private set; }
    public Guid WorkspaceId { get; private set; }
    public Guid TaskId { get; private set; }
    public string Message { get; private set; } = null!;
    public bool IsRead { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Notification()
    {
        // EF Core 用
    }

    public static Notification Create(
        Guid recipientUserId, Guid workspaceId, Guid taskId, string message, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        return new Notification
        {
            Id = Guid.NewGuid(),
            RecipientUserId = recipientUserId,
            WorkspaceId = workspaceId,
            TaskId = taskId,
            Message = message.Length <= MessageMaxLength ? message : message[..MessageMaxLength],
            IsRead = false,
            CreatedAt = now,
        };
    }

    public void MarkAsRead()
    {
        IsRead = true;
    }
}
