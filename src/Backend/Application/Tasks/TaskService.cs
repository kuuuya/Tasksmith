using FableTodo.Application.Abstractions;
using FableTodo.Application.Common;
using FableTodo.Application.Workspaces;
using FableTodo.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace FableTodo.Application.Tasks;

public sealed class TaskService(
    IAppDbContext dbContext,
    IWorkspaceAccess workspaceAccess,
    TimeProvider timeProvider)
{
    public async Task<Result<IReadOnlyList<TaskResponse>>> GetAllAsync(
        Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        if (!await workspaceAccess.IsMemberAsync(workspaceId, userId, cancellationToken))
        {
            return Result.Failure<IReadOnlyList<TaskResponse>>(NotAMember());
        }

        var tasks = await dbContext.Tasks
            .AsNoTracking()
            .Where(t => t.WorkspaceId == workspaceId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<TaskResponse>>(tasks.Select(TaskResponse.FromEntity).ToList());
    }

    public async Task<Result<TaskResponse>> GetByIdAsync(
        Guid workspaceId, Guid id, Guid userId, CancellationToken cancellationToken)
    {
        if (!await workspaceAccess.IsMemberAsync(workspaceId, userId, cancellationToken))
        {
            return Result.Failure<TaskResponse>(NotAMember());
        }

        var task = await dbContext.Tasks
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id && t.WorkspaceId == workspaceId, cancellationToken);

        return task is null
            ? Result.Failure<TaskResponse>(TaskNotFound(id))
            : Result.Success(TaskResponse.FromEntity(task));
    }

    public async Task<Result<TaskResponse>> CreateAsync(
        Guid workspaceId, Guid userId, CreateTaskRequest request, CancellationToken cancellationToken)
    {
        if (!await workspaceAccess.IsMemberAsync(workspaceId, userId, cancellationToken))
        {
            return Result.Failure<TaskResponse>(NotAMember());
        }

        var task = TaskItem.Create(
            workspaceId,
            userId,
            request.Title,
            request.Description,
            request.DueDate,
            request.Recurrence,
            timeProvider.GetUtcNow());

        dbContext.Tasks.Add(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(TaskResponse.FromEntity(task));
    }

    public async Task<Result<TaskResponse>> UpdateAsync(
        Guid workspaceId, Guid id, Guid userId, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        if (!await workspaceAccess.IsMemberAsync(workspaceId, userId, cancellationToken))
        {
            return Result.Failure<TaskResponse>(NotAMember());
        }

        var task = await dbContext.Tasks
            .FirstOrDefaultAsync(t => t.Id == id && t.WorkspaceId == workspaceId, cancellationToken);
        if (task is null)
        {
            return Result.Failure<TaskResponse>(TaskNotFound(id));
        }

        task.UpdateDetails(
            request.Title, request.Description, request.DueDate, request.Recurrence, timeProvider.GetUtcNow());
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(TaskResponse.FromEntity(task));
    }

    public async Task<Result> DeleteAsync(
        Guid workspaceId, Guid id, Guid userId, CancellationToken cancellationToken)
    {
        if (!await workspaceAccess.IsMemberAsync(workspaceId, userId, cancellationToken))
        {
            return Result.Failure(NotAMember());
        }

        var task = await dbContext.Tasks
            .FirstOrDefaultAsync(t => t.Id == id && t.WorkspaceId == workspaceId, cancellationToken);
        if (task is null)
        {
            return Result.Failure(TaskNotFound(id));
        }

        dbContext.Tasks.Remove(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<TaskResponse>> ChangeStatusAsync(
        Guid workspaceId, Guid id, Guid userId, ChangeTaskStatusRequest request, CancellationToken cancellationToken)
    {
        if (!await workspaceAccess.IsMemberAsync(workspaceId, userId, cancellationToken))
        {
            return Result.Failure<TaskResponse>(NotAMember());
        }

        var task = await dbContext.Tasks
            .FirstOrDefaultAsync(t => t.Id == id && t.WorkspaceId == workspaceId, cancellationToken);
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

    private static Error NotAMember() => Error.Forbidden("You are not a member of this workspace.");
}
