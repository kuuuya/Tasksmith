namespace Tasksmith.Domain.Tasks;

/// <summary>イベント列から再構築したタスクの状態。</summary>
public sealed record TaskSnapshot(
    Guid TaskId,
    string Title,
    string? Description,
    DateTimeOffset? DueDate,
    RecurrenceType Recurrence,
    TaskStatus Status,
    bool IsDeleted);

/// <summary>
/// タスクイベント列を畳み込んで状態を再構築する。
/// 「イベントだけで状態を復元できるか」という部分的イベントソーシングの検証に使う (ADR 0006)。
/// </summary>
public static class TaskReplay
{
    public static TaskSnapshot? Replay(IEnumerable<ITaskEvent> events)
    {
        TaskSnapshot? state = null;

        foreach (var taskEvent in events)
        {
            state = Apply(state, taskEvent);
        }

        return state;
    }

    private static TaskSnapshot Apply(TaskSnapshot? state, ITaskEvent taskEvent) => taskEvent switch
    {
        TaskCreatedEvent e => (state, e) switch
        {
            // 削除からの復元 (同じ TaskId で TaskCreatedEvent が再発行される)
            ({ IsDeleted: true }, _) => state with { IsDeleted = false, Title = e.Title },
            _ => new TaskSnapshot(e.TaskId, e.Title, null, null, RecurrenceType.None, TaskStatus.Todo, false),
        },
        TaskUpdatedEvent e => Existing(state, taskEvent) with
        {
            Title = e.NewTitle,
            Description = e.NewDescription,
            DueDate = e.NewDueDate,
            Recurrence = e.NewRecurrence,
        },
        TaskStatusChangedEvent e => Existing(state, taskEvent) with { Status = e.NewStatus },
        TaskDeletedEvent e => Existing(state, taskEvent) with
        {
            // 削除イベントはスナップショットを持つため、復元時の状態もここで確定する
            Title = e.Title,
            Description = e.Description,
            DueDate = e.DueDate,
            Recurrence = e.Recurrence,
            Status = e.Status,
            IsDeleted = true,
        },
        _ => throw new InvalidOperationException($"Unknown task event: {taskEvent.GetType().Name}"),
    };

    private static TaskSnapshot Existing(TaskSnapshot? state, ITaskEvent taskEvent)
        => state ?? throw new InvalidOperationException(
            $"Event {taskEvent.GetType().Name} arrived before TaskCreatedEvent.");
}
