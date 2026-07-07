using FableTodo.Domain.Common;

namespace FableTodo.Domain.Tasks;

public sealed record TaskCreatedEvent(
    Guid TaskId,
    Guid WorkspaceId,
    Guid ActorUserId,
    string Title,
    DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record TaskStatusChangedEvent(
    Guid TaskId,
    Guid WorkspaceId,
    Guid ActorUserId,
    string Title,
    TaskStatus OldStatus,
    TaskStatus NewStatus,
    DateTimeOffset OccurredAt) : IDomainEvent;
