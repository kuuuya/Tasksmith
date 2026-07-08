using Tasksmith.Application.Abstractions;
using Tasksmith.Application.Common.Events;
using Tasksmith.Domain.Audit;
using Tasksmith.Domain.Common;
using Tasksmith.Domain.Tasks;

namespace Tasksmith.Application.Audit;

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
