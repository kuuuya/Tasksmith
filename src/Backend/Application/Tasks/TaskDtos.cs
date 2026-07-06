using FableTodo.Domain.Tasks;
using TaskStatus = FableTodo.Domain.Tasks.TaskStatus;

namespace FableTodo.Application.Tasks;

public sealed record CreateTaskRequest(string Title, string? Description, DateTimeOffset? DueDate);

public sealed record UpdateTaskRequest(string Title, string? Description, DateTimeOffset? DueDate);

public sealed record ChangeTaskStatusRequest(TaskStatus Status);

public sealed record TaskResponse(
    Guid Id,
    string Title,
    string? Description,
    DateTimeOffset? DueDate,
    TaskStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static TaskResponse FromEntity(TaskItem task) => new(
        task.Id,
        task.Title,
        task.Description,
        task.DueDate,
        task.Status,
        task.CreatedAt,
        task.UpdatedAt);
}
