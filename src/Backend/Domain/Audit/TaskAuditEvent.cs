namespace Tasksmith.Domain.Audit;

/// <summary>
/// タスク変更の監査レコード (append-only)。ペイロードはドメインイベントの JSON。
/// タスク削除後も履歴を残すため Tasks への FK は張らない (ADR 0006)。
/// </summary>
public sealed class TaskAuditEvent
{
    public const int EventTypeMaxLength = 200;

    /// <summary>連番 (IDENTITY)。タスク内・全体の時系列順序を保証する。</summary>
    public long Id { get; private set; }

    public Guid TaskId { get; private set; }
    public Guid WorkspaceId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public string EventType { get; private set; } = null!;
    public string Payload { get; private set; } = null!;
    public DateTimeOffset OccurredAt { get; private set; }

    private TaskAuditEvent()
    {
        // EF Core 用
    }

    public static TaskAuditEvent Create(
        Guid taskId,
        Guid workspaceId,
        Guid actorUserId,
        string eventType,
        string payload,
        DateTimeOffset occurredAt)
        => new()
        {
            TaskId = taskId,
            WorkspaceId = workspaceId,
            ActorUserId = actorUserId,
            EventType = eventType,
            Payload = payload,
            OccurredAt = occurredAt,
        };
}
