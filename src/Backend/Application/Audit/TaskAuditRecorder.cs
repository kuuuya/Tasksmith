using FableTodo.Application.Abstractions;
using FableTodo.Application.Common.Events;
using FableTodo.Domain.Audit;
using FableTodo.Domain.Common;
using FableTodo.Domain.Tasks;

namespace FableTodo.Application.Audit;

/// <summary>
/// タスクイベントを監査ストリームに追記する。Undo の根拠になるため
/// Outbox を通さず、呼び出し元の SaveChanges と同一トランザクションで書き込む (ADR 0006)。
/// </summary>
public sealed class TaskAuditRecorder(IAppDbContext dbContext, DomainEventJsonSerializer serializer)
{
    public void Record(IReadOnlyList<IDomainEvent> domainEvents)
    {
        foreach (var taskEvent in domainEvents.OfType<ITaskEvent>())
        {
            dbContext.TaskAuditEvents.Add(TaskAuditEvent.Create(
                taskEvent.TaskId,
                taskEvent.WorkspaceId,
                taskEvent.ActorUserId,
                serializer.GetEventTypeName(taskEvent),
                serializer.Serialize(taskEvent),
                taskEvent.OccurredAt));
        }
    }
}
