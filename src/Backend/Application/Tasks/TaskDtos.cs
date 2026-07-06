using FableTodo.Domain.Tasks;

namespace FableTodo.Application.Tasks;

public sealed record CreateTaskRequest(string Title, string? Description, DateTimeOffset? DueDate);

public sealed record UpdateTaskRequest(string Title, string? Description, DateTimeOffset? DueDate);

public sealed record TaskResponse(
    Guid Id,
    string Title,
    string? Description,
    DateTimeOffset? DueDate,
    bool IsCompleted,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static TaskResponse FromEntity(TaskItem task) => new(
        task.Id,
        task.Title,
        task.Description,
        task.DueDate,
        task.IsCompleted,
        task.CreatedAt,
        task.UpdatedAt);
}
