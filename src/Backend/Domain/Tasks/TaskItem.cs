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
        DateTimeOffset now)
    {
        ValidateRecurrence(recurrence, dueDate);

        var newDueDate = dueDate?.ToUniversalTime();
        if (newDueDate != DueDate)
        {
            // 期限が変わったら改めてリマインド対象にする
            ReminderSentAt = null;
        }

        Title = ValidateTitle(title);
        Description = ValidateDescription(description);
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
