using FableTodo.Application.Abstractions;
using FableTodo.Application.Common.Events;
using FableTodo.Domain.Activities;
using FableTodo.Domain.Tasks;

namespace FableTodo.Application.Activities;

public sealed class TaskCreatedActivityLogHandler(IAppDbContext dbContext)
    : IDomainEventHandler<TaskCreatedEvent>
{
    public Task HandleAsync(TaskCreatedEvent domainEvent, CancellationToken cancellationToken)
    {
        dbContext.ActivityLogs.Add(ActivityLog.TaskCreated(
            domainEvent.WorkspaceId,
            domainEvent.TaskId,
            domainEvent.ActorUserId,
            domainEvent.Title,
            domainEvent.OccurredAt));

        return Task.CompletedTask;
    }
}

public sealed class TaskUpdatedActivityLogHandler(IAppDbContext dbContext)
    : IDomainEventHandler<TaskUpdatedEvent>
{
    public Task HandleAsync(TaskUpdatedEvent domainEvent, CancellationToken cancellationToken)
    {
        dbContext.ActivityLogs.Add(ActivityLog.TaskUpdated(
            domainEvent.WorkspaceId,
            domainEvent.TaskId,
            domainEvent.ActorUserId,
            domainEvent.NewTitle,
            domainEvent.OccurredAt));

        return Task.CompletedTask;
    }
}

public sealed class TaskDeletedActivityLogHandler(IAppDbContext dbContext)
    : IDomainEventHandler<TaskDeletedEvent>
{
    public Task HandleAsync(TaskDeletedEvent domainEvent, CancellationToken cancellationToken)
    {
        dbContext.ActivityLogs.Add(ActivityLog.TaskDeleted(
            domainEvent.WorkspaceId,
            domainEvent.TaskId,
            domainEvent.ActorUserId,
            domainEvent.Title,
            domainEvent.OccurredAt));

        return Task.CompletedTask;
    }
}

public sealed class TaskStatusChangedActivityLogHandler(IAppDbContext dbContext)
    : IDomainEventHandler<TaskStatusChangedEvent>
{
    public Task HandleAsync(TaskStatusChangedEvent domainEvent, CancellationToken cancellationToken)
    {
        dbContext.ActivityLogs.Add(ActivityLog.TaskStatusChanged(
            domainEvent.WorkspaceId,
            domainEvent.TaskId,
            domainEvent.ActorUserId,
            domainEvent.Title,
            domainEvent.OldStatus,
            domainEvent.NewStatus,
            domainEvent.OccurredAt));

        return Task.CompletedTask;
    }
}
