namespace FableTodo.Domain.Tasks;

public sealed class TaskItem
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    public Guid Id { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateTimeOffset? DueDate { get; private set; }
    public TaskStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private TaskItem()
    {
        // EF Core 用
    }

    public static TaskItem Create(string title, string? description, DateTimeOffset? dueDate, DateTimeOffset now)
    {
        return new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = ValidateTitle(title),
            Description = ValidateDescription(description),
            DueDate = dueDate?.ToUniversalTime(),
            Status = TaskStatus.Todo,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public void UpdateDetails(string title, string? description, DateTimeOffset? dueDate, DateTimeOffset now)
    {
        Title = ValidateTitle(title);
        Description = ValidateDescription(description);
        DueDate = dueDate?.ToUniversalTime();
        UpdatedAt = now;
    }

    /// <summary>
    /// 状態を遷移させる。ワークフロー上許可されない遷移の場合は false を返し、状態を変えない。
    /// </summary>
    public bool TryChangeStatus(TaskStatus newStatus, DateTimeOffset now)
    {
        if (!TaskWorkflow.CanTransition(Status, newStatus))
        {
            return false;
        }

        Status = newStatus;
        UpdatedAt = now;
        return true;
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
