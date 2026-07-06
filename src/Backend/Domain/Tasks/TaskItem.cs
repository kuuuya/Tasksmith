namespace FableTodo.Domain.Tasks;

/// <summary>
/// Stage 1: あえて素朴なタスク。状態は IsCompleted のみ(Stage 2 で TaskStatus へ置き換える予定)。
/// </summary>
public sealed class TaskItem
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    public Guid Id { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateTimeOffset? DueDate { get; private set; }
    public bool IsCompleted { get; private set; }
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
            IsCompleted = false,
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

    public void Complete(DateTimeOffset now)
    {
        if (IsCompleted)
        {
            return;
        }

        IsCompleted = true;
        UpdatedAt = now;
    }

    public void Reopen(DateTimeOffset now)
    {
        if (!IsCompleted)
        {
            return;
        }

        IsCompleted = false;
        UpdatedAt = now;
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
