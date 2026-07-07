using FableTodo.Application.Abstractions;
using FableTodo.Application.Common;
using FableTodo.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace FableTodo.Application.Tasks;

public sealed class TaskService(IAppDbContext dbContext, TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<TaskResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var tasks = await dbContext.Tasks
            .AsNoTracking()
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        return tasks.Select(TaskResponse.FromEntity).ToList();
    }

    public async Task<Result<TaskResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var task = await dbContext.Tasks
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        return task is null
            ? Result.Failure<TaskResponse>(TaskNotFound(id))
            : Result.Success(TaskResponse.FromEntity(task));
    }

    public async Task<TaskResponse> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = TaskItem.Create(
            request.Title, request.Description, request.DueDate, request.Recurrence, timeProvider.GetUtcNow());

        dbContext.Tasks.Add(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        return TaskResponse.FromEntity(task);
    }

    public async Task<Result<TaskResponse>> UpdateAsync(Guid id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await dbContext.Tasks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (task is null)
        {
            return Result.Failure<TaskResponse>(TaskNotFound(id));
        }

        task.UpdateDetails(
            request.Title, request.Description, request.DueDate, request.Recurrence, timeProvider.GetUtcNow());
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(TaskResponse.FromEntity(task));
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var task = await dbContext.Tasks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (task is null)
        {
            return Result.Failure(TaskNotFound(id));
        }

        dbContext.Tasks.Remove(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<TaskResponse>> ChangeStatusAsync(
        Guid id,
        ChangeTaskStatusRequest request,
        CancellationToken cancellationToken)
    {
        var task = await dbContext.Tasks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (task is null)
        {
            return Result.Failure<TaskResponse>(TaskNotFound(id));
        }

        var now = timeProvider.GetUtcNow();
        if (!task.TryChangeStatus(request.Status, now))
        {
            return Result.Failure<TaskResponse>(
                Error.Conflict($"Cannot transition task from '{task.Status}' to '{request.Status}'."));
        }

        // 繰り返しタスクは完了時に次回分を生成する (ADR 0003)
        if (request.Status == Domain.Tasks.TaskStatus.Done)
        {
            var nextOccurrence = task.CreateNextOccurrence(now);
            if (nextOccurrence is not null)
            {
                dbContext.Tasks.Add(nextOccurrence);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(TaskResponse.FromEntity(task));
    }

    private static Error TaskNotFound(Guid id) => Error.NotFound($"Task '{id}' was not found.");
}
