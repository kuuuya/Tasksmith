using FableTodo.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace FableTodo.Application.Workspaces;

public sealed class WorkspaceAccess(IAppDbContext dbContext) : IWorkspaceAccess
{
    public Task<bool> IsMemberAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
        => dbContext.WorkspaceMembers
            .AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);
}
