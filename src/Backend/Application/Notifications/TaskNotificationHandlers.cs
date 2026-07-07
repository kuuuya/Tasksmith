using FableTodo.Application.Abstractions;
using FableTodo.Application.Common.Events;
using FableTodo.Application.Workspaces;
using FableTodo.Domain.Notifications;
using FableTodo.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using TaskStatus = FableTodo.Domain.Tasks.TaskStatus;

namespace FableTodo.Application.Notifications;

/// <summary>タスク作成を操作者以外のワークスペースメンバーへ通知する。</summary>
public sealed class TaskCreatedNotificationHandler(
    IAppDbContext dbContext,
    IWorkspaceAccess workspaceAccess) : IDomainEventHandler<TaskCreatedEvent>
{
    public async Task HandleAsync(TaskCreatedEvent domainEvent, CancellationToken cancellationToken)
    {
        var message = await NotificationMessages.BuildAsync(
            dbContext, domainEvent.ActorUserId, $"「{domainEvent.Title}」を作成しました", cancellationToken);

        await NotificationMessages.NotifyMembersExceptActorAsync(
            dbContext, workspaceAccess, domainEvent.WorkspaceId, domainEvent.ActorUserId,
            domainEvent.TaskId, message, domainEvent.OccurredAt, cancellationToken);
    }
}

/// <summary>タスク完了を操作者以外のワークスペースメンバーへ通知する。</summary>
public sealed class TaskCompletedNotificationHandler(
    IAppDbContext dbContext,
    IWorkspaceAccess workspaceAccess) : IDomainEventHandler<TaskStatusChangedEvent>
{
    public async Task HandleAsync(TaskStatusChangedEvent domainEvent, CancellationToken cancellationToken)
    {
        // 通知するのは完了時のみ。途中の遷移はアクティビティログにだけ残す
        if (domainEvent.NewStatus != TaskStatus.Done)
        {
            return;
        }

        var message = await NotificationMessages.BuildAsync(
            dbContext, domainEvent.ActorUserId, $"「{domainEvent.Title}」を完了にしました", cancellationToken);

        await NotificationMessages.NotifyMembersExceptActorAsync(
            dbContext, workspaceAccess, domainEvent.WorkspaceId, domainEvent.ActorUserId,
            domainEvent.TaskId, message, domainEvent.OccurredAt, cancellationToken);
    }
}

internal static class NotificationMessages
{
    public static async Task<string> BuildAsync(
        IAppDbContext dbContext, Guid actorUserId, string body, CancellationToken cancellationToken)
    {
        var actorName = await dbContext.Users
            .Where(u => u.Id == actorUserId)
            .Select(u => u.DisplayName)
            .FirstOrDefaultAsync(cancellationToken);

        return $"{actorName ?? "誰か"}が{body}";
    }

    public static async Task NotifyMembersExceptActorAsync(
        IAppDbContext dbContext,
        IWorkspaceAccess workspaceAccess,
        Guid workspaceId,
        Guid actorUserId,
        Guid taskId,
        string message,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken)
    {
        var memberIds = await workspaceAccess.GetMemberUserIdsAsync(workspaceId, cancellationToken);

        foreach (var memberId in memberIds.Where(id => id != actorUserId))
        {
            dbContext.Notifications.Add(
                Notification.Create(memberId, workspaceId, taskId, message, occurredAt));
        }
    }
}
