using Tasksmith.Domain.Common;

namespace Tasksmith.Domain.Tasks;

/// <summary>タスクに関するイベントの共通契約。監査ストリームの記録に使う (ADR 0006)。</summary>
public interface ITaskEvent : IDomainEvent
{
    Guid TaskId { get; }
    Guid WorkspaceId { get; }
    Guid ActorUserId { get; }
}

public sealed record TaskCreatedEvent(
    Guid TaskId,
    Guid WorkspaceId,
    Guid ActorUserId,
    string Title,
    DateTimeOffset OccurredAt) : ITaskEvent;

public sealed record TaskStatusChangedEvent(
    Guid TaskId,
    Guid WorkspaceId,
    Guid ActorUserId,
    string Title,
    TaskStatus OldStatus,
    TaskStatus NewStatus,
    DateTimeOffset OccurredAt) : ITaskEvent;

public sealed record TaskUpdatedEvent(
    Guid TaskId,
    Guid WorkspaceId,
    Guid ActorUserId,
    string OldTitle,
    string NewTitle,
    string? OldDescription,
    string? NewDescription,
    DateTimeOffset? OldDueDate,
    DateTimeOffset? NewDueDate,
    RecurrenceType OldRecurrence,
    RecurrenceType NewRecurrence,
    DateTimeOffset OccurredAt) : ITaskEvent;

/// <summary>復元 (削除の Undo) に必要なスナップショットを保持する。</summary>
public sealed record TaskDeletedEvent(
    Guid TaskId,
    Guid WorkspaceId,
    Guid ActorUserId,
    string Title,
    string? Description,
    DateTimeOffset? DueDate,
    RecurrenceType Recurrence,
    TaskStatus Status,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset OccurredAt) : ITaskEvent;
