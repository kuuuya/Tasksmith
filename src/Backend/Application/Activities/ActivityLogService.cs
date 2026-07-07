using FableTodo.Application.Abstractions;
using FableTodo.Application.Common;
using FableTodo.Application.Workspaces;
using FableTodo.Domain.Activities;
using Microsoft.EntityFrameworkCore;
using TaskStatus = FableTodo.Domain.Tasks.TaskStatus;

namespace FableTodo.Application.Activities;

public sealed record ActivityLogResponse(
    Guid Id,
    Guid TaskId,
    string ActorDisplayName,
    ActivityAction Action,
    string TaskTitle,
    TaskStatus? OldStatus,
    TaskStatus? NewStatus,
    DateTimeOffset OccurredAt);

public sealed class ActivityLogService(IAppDbContext dbContext, IWorkspaceAccess workspaceAccess)
{
    private const int MaxEntries = 50;

    public async Task<Result<IReadOnlyList<ActivityLogResponse>>> GetForWorkspaceAsync(
        Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        if (!await workspaceAccess.IsMemberAsync(workspaceId, userId, cancellationToken))
        {
            return Result.Failure<IReadOnlyList<ActivityLogResponse>>(
                Error.Forbidden("You are not a member of this workspace."));
        }

        var activities = await dbContext.ActivityLogs
            .AsNoTracking()
            .Where(a => a.WorkspaceId == workspaceId)
            .OrderByDescending(a => a.OccurredAt)
            .Take(MaxEntries)
            .Join(
                dbContext.Users,
                a => a.ActorUserId,
                u => u.Id,
                (a, u) => new ActivityLogResponse(
                    a.Id, a.TaskId, u.DisplayName, a.Action, a.TaskTitle, a.OldStatus, a.NewStatus, a.OccurredAt))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<ActivityLogResponse>>(activities);
    }
}
