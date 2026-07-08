using Tasksmith.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Tasksmith.Application.Workspaces;

public sealed class WorkspaceAccess(IAppDbContext dbContext) : IWorkspaceAccess
{
    public Task<bool> IsMemberAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
        => dbContext.WorkspaceMembers
            .AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetMemberUserIdsAsync(
        Guid workspaceId, CancellationToken cancellationToken)
        => await dbContext.WorkspaceMembers
            .Where(m => m.WorkspaceId == workspaceId)
            .Select(m => m.UserId)
            .ToListAsync(cancellationToken);
}
