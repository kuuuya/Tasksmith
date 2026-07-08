using Tasksmith.Domain.Tasks;
using TaskStatus = Tasksmith.Domain.Tasks.TaskStatus;

namespace Tasksmith.Application.Tasks;

public sealed record CreateTaskRequest(
    string Title,
    string? Description,
    DateTimeOffset? DueDate,
    RecurrenceType Recurrence = RecurrenceType.None);

public sealed record UpdateTaskRequest(
    string Title,
    string? Description,
    DateTimeOffset? DueDate,
    RecurrenceType Recurrence = RecurrenceType.None);

public sealed record ChangeTaskStatusRequest(TaskStatus Status);

public sealed record TaskResponse(
    Guid Id,
    string Title,
    string? Description,
    DateTimeOffset? DueDate,
    TaskStatus Status,
    RecurrenceType Recurrence,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static TaskResponse FromEntity(TaskItem task) => new(
        task.Id,
        task.Title,
        task.Description,
        task.DueDate,
        task.Status,
        task.Recurrence,
        task.CreatedAt,
        task.UpdatedAt);
}
