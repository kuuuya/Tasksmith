using FableTodo.Application.Abstractions;
using FableTodo.Application.Common;
using FableTodo.Application.Common.Events;
using FableTodo.Application.Workspaces;
using FableTodo.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using TaskStatus = FableTodo.Domain.Tasks.TaskStatus;

namespace FableTodo.Application.Audit;

public sealed record TaskHistoryEntryResponse(
    long Id,
    string EventType,
    string ActorDisplayName,
    string Summary,
    DateTimeOffset OccurredAt);

public sealed class TaskHistoryService(
    IAppDbContext dbContext,
    IWorkspaceAccess workspaceAccess,
    DomainEventJsonSerializer serializer)
{
    private static readonly Dictionary<TaskStatus, string> StatusLabels = new()
    {
        [TaskStatus.Todo] = "未着手",
        [TaskStatus.InProgress] = "進行中",
        [TaskStatus.InReview] = "レビュー中",
        [TaskStatus.Done] = "完了",
    };

    public async Task<Result<IReadOnlyList<TaskHistoryEntryResponse>>> GetForTaskAsync(
        Guid workspaceId, Guid taskId, Guid userId, CancellationToken cancellationToken)
    {
        if (!await workspaceAccess.IsMemberAsync(workspaceId, userId, cancellationToken))
        {
            return Result.Failure<IReadOnlyList<TaskHistoryEntryResponse>>(
                Error.Forbidden("You are not a member of this workspace."));
        }

        var auditEvents = await dbContext.TaskAuditEvents
            .AsNoTracking()
            .Where(a => a.TaskId == taskId && a.WorkspaceId == workspaceId)
            .OrderByDescending(a => a.Id)
            .Join(
                dbContext.Users,
                a => a.ActorUserId,
                u => u.Id,
                (a, u) => new { Audit = a, ActorName = u.DisplayName })
            .ToListAsync(cancellationToken);

        IReadOnlyList<TaskHistoryEntryResponse> entries = auditEvents
            .Select(x => new TaskHistoryEntryResponse(
                x.Audit.Id,
                x.Audit.EventType,
                x.ActorName,
                BuildSummary(serializer.Deserialize(x.Audit.EventType, x.Audit.Payload)),
                x.Audit.OccurredAt))
            .ToList();

        return Result.Success(entries);
    }

    private static string BuildSummary(object domainEvent) => domainEvent switch
    {
        TaskCreatedEvent e => $"タスク「{e.Title}」を作成",
        TaskStatusChangedEvent e =>
            $"状態を {StatusLabels[e.OldStatus]} → {StatusLabels[e.NewStatus]} に変更",
        TaskUpdatedEvent e => BuildUpdateSummary(e),
        TaskDeletedEvent e => $"タスク「{e.Title}」を削除",
        _ => "不明な操作",
    };

    private static string BuildUpdateSummary(TaskUpdatedEvent e)
    {
        var changes = new List<string>();
        if (e.OldTitle != e.NewTitle)
        {
            changes.Add($"タイトルを「{e.OldTitle}」→「{e.NewTitle}」");
        }

        if (e.OldDescription != e.NewDescription)
        {
            changes.Add("説明");
        }

        if (e.OldDueDate != e.NewDueDate)
        {
            changes.Add("期限");
        }

        if (e.OldRecurrence != e.NewRecurrence)
        {
            changes.Add("繰り返し");
        }

        return changes.Count == 0 ? "変更なし" : $"{string.Join("、", changes)}を変更";
    }
}
