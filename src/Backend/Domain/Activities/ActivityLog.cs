using TaskStatus = Tasksmith.Domain.Tasks.TaskStatus;

namespace Tasksmith.Domain.Activities;

public enum ActivityAction
{
    TaskCreated,
    TaskStatusChanged,
    TaskUpdated,
    TaskDeleted,
}

/// <summary>
/// ワークスペース内の操作履歴。タスク削除後も残せるようタイトルをスナップショットで保持する。
/// </summary>
public sealed class ActivityLog
{
    public Guid Id { get; private set; }
    public Guid WorkspaceId { get; private set; }
    public Guid TaskId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public ActivityAction Action { get; private set; }
    public string TaskTitle { get; private set; } = null!;
    public TaskStatus? OldStatus { get; private set; }
    public TaskStatus? NewStatus { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    private ActivityLog()
    {
        // EF Core 用
    }

    public static ActivityLog TaskCreated(
        Guid workspaceId, Guid taskId, Guid actorUserId, string taskTitle, DateTimeOffset occurredAt)
        => new()
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            TaskId = taskId,
            ActorUserId = actorUserId,
            Action = ActivityAction.TaskCreated,
            TaskTitle = taskTitle,
            OccurredAt = occurredAt,
        };

    public static ActivityLog TaskUpdated(
        Guid workspaceId, Guid taskId, Guid actorUserId, string taskTitle, DateTimeOffset occurredAt)
        => new()
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            TaskId = taskId,
            ActorUserId = actorUserId,
            Action = ActivityAction.TaskUpdated,
            TaskTitle = taskTitle,
            OccurredAt = occurredAt,
        };

    public static ActivityLog TaskDeleted(
        Guid workspaceId, Guid taskId, Guid actorUserId, string taskTitle, DateTimeOffset occurredAt)
        => new()
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            TaskId = taskId,
            ActorUserId = actorUserId,
            Action = ActivityAction.TaskDeleted,
            TaskTitle = taskTitle,
            OccurredAt = occurredAt,
        };

    public static ActivityLog TaskStatusChanged(
        Guid workspaceId,
        Guid taskId,
        Guid actorUserId,
        string taskTitle,
        TaskStatus oldStatus,
        TaskStatus newStatus,
        DateTimeOffset occurredAt)
        => new()
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            TaskId = taskId,
            ActorUserId = actorUserId,
            Action = ActivityAction.TaskStatusChanged,
            TaskTitle = taskTitle,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            OccurredAt = occurredAt,
        };
}
