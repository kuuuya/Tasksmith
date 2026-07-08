using Tasksmith.Application.Abstractions;
using Tasksmith.Application.Audit;
using Tasksmith.Application.Common;
using Tasksmith.Application.Common.Events;
using Tasksmith.Application.Workspaces;
using Tasksmith.Domain.Common;
using Tasksmith.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Tasksmith.Application.Tasks;

public sealed record UndoResponse(string UndoneEventType, TaskResponse? Task);

/// <summary>
/// タスクの最後の監査イベントの逆操作を適用する。逆操作も通常のイベントとして
/// 記録されるため、履歴は改竄されず Undo の Undo は Redo になる (ADR 0006)。
/// </summary>
public sealed class TaskUndoService(
    IAppDbContext dbContext,
    IWorkspaceAccess workspaceAccess,
    TaskAuditRecorder auditRecorder,
    IDomainEventDispatcher eventDispatcher,
    DomainEventJsonSerializer serializer,
    TimeProvider timeProvider)
{
    public async Task<Result<UndoResponse>> UndoLastAsync(
        Guid workspaceId, Guid taskId, Guid userId, CancellationToken cancellationToken)
    {
        if (!await workspaceAccess.IsMemberAsync(workspaceId, userId, cancellationToken))
        {
            return Result.Failure<UndoResponse>(Error.Forbidden("You are not a member of this workspace."));
        }

        var lastAudit = await dbContext.TaskAuditEvents
            .Where(a => a.TaskId == taskId && a.WorkspaceId == workspaceId)
            .OrderByDescending(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (lastAudit is null)
        {
            return Result.Failure<UndoResponse>(
                Error.NotFound($"No operations to undo for task '{taskId}'."));
        }

        var lastEvent = serializer.Deserialize(lastAudit.EventType, lastAudit.Payload);
        var task = await dbContext.Tasks
            .FirstOrDefaultAsync(t => t.Id == taskId && t.WorkspaceId == workspaceId, cancellationToken);
        var now = timeProvider.GetUtcNow();

        switch (lastEvent)
        {
            // 作成の取り消し = 削除
            case TaskCreatedEvent when task is not null:
                {
                    task.MarkDeleted(userId, now);
                    await RecordAndDispatchAsync(task, cancellationToken);
                    dbContext.Tasks.Remove(task);
                    await dbContext.SaveChangesAsync(cancellationToken);
                    return Result.Success(new UndoResponse(lastAudit.EventType, null));
                }

            // 状態変更の取り消し = 元の状態へ巻き戻し (ワークフロー遷移ルールはバイパス)
            case TaskStatusChangedEvent statusChanged when task is not null:
                {
                    task.RevertStatus(statusChanged.OldStatus, userId, now);
                    await RecordAndDispatchAsync(task, cancellationToken);
                    await dbContext.SaveChangesAsync(cancellationToken);
                    return Result.Success(new UndoResponse(lastAudit.EventType, TaskResponse.FromEntity(task)));
                }

            // 更新の取り消し = 旧値を再適用
            case TaskUpdatedEvent updated when task is not null:
                {
                    task.UpdateDetails(
                        updated.OldTitle, updated.OldDescription, updated.OldDueDate, updated.OldRecurrence,
                        userId, now);
                    await RecordAndDispatchAsync(task, cancellationToken);
                    await dbContext.SaveChangesAsync(cancellationToken);
                    return Result.Success(new UndoResponse(lastAudit.EventType, TaskResponse.FromEntity(task)));
                }

            // 削除の取り消し = スナップショットから同じ Id で復元
            case TaskDeletedEvent deleted when task is null:
                {
                    var restored = TaskItem.Restore(
                        deleted.TaskId, deleted.WorkspaceId, deleted.CreatedByUserId,
                        deleted.Title, deleted.Description, deleted.DueDate,
                        deleted.Recurrence, deleted.Status, deleted.CreatedAt,
                        userId, now);
                    dbContext.Tasks.Add(restored);
                    await RecordAndDispatchAsync(restored, cancellationToken);
                    await dbContext.SaveChangesAsync(cancellationToken);
                    return Result.Success(new UndoResponse(lastAudit.EventType, TaskResponse.FromEntity(restored)));
                }

            default:
                // 監査イベントと現在の状態が食い違っている (例: 最後が作成なのにタスクが存在しない)
                return Result.Failure<UndoResponse>(
                    Error.Conflict("The last operation cannot be undone in the current state."));
        }
    }

    private async Task RecordAndDispatchAsync(Entity entity, CancellationToken cancellationToken)
    {
        auditRecorder.Record(entity.DomainEvents);
        await eventDispatcher.DispatchAsync(entity.DomainEvents, cancellationToken);
        entity.ClearDomainEvents();
    }
}
