using FableTodo.Domain.Common;

namespace FableTodo.Domain.Tasks;

public sealed class TaskItem : Entity
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    public Guid Id { get; private set; }
    public Guid WorkspaceId { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateTimeOffset? DueDate { get; private set; }
    public TaskStatus Status { get; private set; }
    public RecurrenceType Recurrence { get; private set; }
    public DateTimeOffset? ReminderSentAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private TaskItem()
    {
        // EF Core 用
    }

    public static TaskItem Create(
        Guid workspaceId,
        Guid createdByUserId,
        string title,
        string? description,
        DateTimeOffset? dueDate,
        RecurrenceType recurrence,
        DateTimeOffset now)
    {
        ValidateRecurrence(recurrence, dueDate);

        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            CreatedByUserId = createdByUserId,
            Title = ValidateTitle(title),
            Description = ValidateDescription(description),
            DueDate = dueDate?.ToUniversalTime(),
            Status = TaskStatus.Todo,
            Recurrence = recurrence,
            ReminderSentAt = null,
            CreatedAt = now,
            UpdatedAt = now,
        };

        task.RaiseDomainEvent(new TaskCreatedEvent(task.Id, workspaceId, createdByUserId, task.Title, now));
        return task;
    }

    public void UpdateDetails(
        string title,
        string? description,
        DateTimeOffset? dueDate,
        RecurrenceType recurrence,
        Guid actorUserId,
        DateTimeOffset now)
    {
        ValidateRecurrence(recurrence, dueDate);

        var newTitle = ValidateTitle(title);
        var newDescription = ValidateDescription(description);
        var newDueDate = dueDate?.ToUniversalTime();

        var changed = newTitle != Title
            || newDescription != Description
            || newDueDate != DueDate
            || recurrence != Recurrence;
        if (!changed)
        {
            return;
        }

        if (newDueDate != DueDate)
        {
            // 期限が変わったら改めてリマインド対象にする
            ReminderSentAt = null;
        }

        RaiseDomainEvent(new TaskUpdatedEvent(
            Id, WorkspaceId, actorUserId,
            Title, newTitle,
            Description, newDescription,
            DueDate, newDueDate,
            Recurrence, recurrence,
            now));

        Title = newTitle;
        Description = newDescription;
        DueDate = newDueDate;
        Recurrence = recurrence;
        UpdatedAt = now;
    }

    /// <summary>
    /// 状態を遷移させる。ワークフロー上許可されない遷移の場合は false を返し、状態を変えない。
    /// </summary>
    public bool TryChangeStatus(TaskStatus newStatus, Guid actorUserId, DateTimeOffset now)
    {
        if (!TaskWorkflow.CanTransition(Status, newStatus))
        {
            return false;
        }

        var oldStatus = Status;
        Status = newStatus;
        UpdatedAt = now;

        RaiseDomainEvent(new TaskStatusChangedEvent(
            Id, WorkspaceId, actorUserId, Title, oldStatus, newStatus, now));
        return true;
    }

    /// <summary>
    /// 繰り返しタスクの次回分を生成する。繰り返しなしの場合は null を返す。
    /// 永続化は呼び出し側 (Application Service) の責務 (ADR 0003)。
    /// </summary>
    public TaskItem? CreateNextOccurrence(DateTimeOffset now)
    {
        if (Recurrence == RecurrenceType.None || DueDate is null)
        {
            return null;
        }

        var nextDueDate = Recurrence switch
        {
            RecurrenceType.Daily => DueDate.Value.AddDays(1),
            RecurrenceType.Weekly => DueDate.Value.AddDays(7),
            RecurrenceType.Monthly => DueDate.Value.AddMonths(1),
            _ => throw new InvalidOperationException($"Unknown recurrence type: {Recurrence}"),
        };

        return Create(WorkspaceId, CreatedByUserId, Title, Description, nextDueDate, Recurrence, now);
    }

    public void MarkReminderSent(DateTimeOffset now)
    {
        ReminderSentAt = now;
    }

    /// <summary>削除の直前に呼び、復元用スナップショット付きの削除イベントを発行する (ADR 0006)。</summary>
    public void MarkDeleted(Guid actorUserId, DateTimeOffset now)
    {
        RaiseDomainEvent(new TaskDeletedEvent(
            Id, WorkspaceId, actorUserId,
            Title, Description, DueDate, Recurrence, Status, CreatedByUserId, CreatedAt,
            now));
    }

    /// <summary>
    /// Undo 用の状態巻き戻し。直前操作の取り消しなのでワークフロー遷移ルールをバイパスする (ADR 0006)。
    /// </summary>
    public void RevertStatus(TaskStatus targetStatus, Guid actorUserId, DateTimeOffset now)
    {
        if (Status == targetStatus)
        {
            return;
        }

        var oldStatus = Status;
        Status = targetStatus;
        UpdatedAt = now;

        RaiseDomainEvent(new TaskStatusChangedEvent(
            Id, WorkspaceId, actorUserId, Title, oldStatus, targetStatus, now));
    }

    /// <summary>削除の Undo。スナップショットから同じ Id で復元する (ADR 0006)。</summary>
    public static TaskItem Restore(
        Guid id,
        Guid workspaceId,
        Guid createdByUserId,
        string title,
        string? description,
        DateTimeOffset? dueDate,
        RecurrenceType recurrence,
        TaskStatus status,
        DateTimeOffset createdAt,
        Guid actorUserId,
        DateTimeOffset now)
    {
        var task = new TaskItem
        {
            Id = id,
            WorkspaceId = workspaceId,
            CreatedByUserId = createdByUserId,
            Title = title,
            Description = description,
            DueDate = dueDate,
            Status = status,
            Recurrence = recurrence,
            ReminderSentAt = null,
            CreatedAt = createdAt,
            UpdatedAt = now,
        };

        task.RaiseDomainEvent(new TaskCreatedEvent(id, workspaceId, actorUserId, title, now));
        return task;
    }

    private static void ValidateRecurrence(RecurrenceType recurrence, DateTimeOffset? dueDate)
    {
        if (recurrence != RecurrenceType.None && dueDate is null)
        {
            throw new ArgumentException("Recurring tasks require a due date.", nameof(dueDate));
        }
    }

    private static string ValidateTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        var trimmed = title.Trim();
        if (trimmed.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Title must be {TitleMaxLength} characters or fewer.", nameof(title));
        }

        return trimmed;
    }

    private static string? ValidateDescription(string? description)
    {
        if (description is null)
        {
            return null;
        }

        if (description.Length > DescriptionMaxLength)
        {
            throw new ArgumentException($"Description must be {DescriptionMaxLength} characters or fewer.", nameof(description));
        }

        return description;
    }
}
