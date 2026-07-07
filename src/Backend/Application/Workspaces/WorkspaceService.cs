using FableTodo.Application.Abstractions;
using FableTodo.Application.Common;
using FableTodo.Domain.Users;
using FableTodo.Domain.Workspaces;
using Microsoft.EntityFrameworkCore;

namespace FableTodo.Application.Workspaces;

public sealed class WorkspaceService(IAppDbContext dbContext, TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<WorkspaceResponse>> GetMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await dbContext.WorkspaceMembers
            .Where(m => m.UserId == userId)
            .Join(
                dbContext.Workspaces,
                m => m.WorkspaceId,
                w => w.Id,
                (m, w) => new { Workspace = w, m.Role, w.CreatedAt })
            .OrderBy(x => x.CreatedAt)
            .Select(x => new WorkspaceResponse(x.Workspace.Id, x.Workspace.Name, x.Role))
            .ToListAsync(cancellationToken);
    }

    public async Task<WorkspaceResponse> CreateAsync(
        Guid userId, CreateWorkspaceRequest request, CancellationToken cancellationToken)
    {
        var workspace = Workspace.Create(request.Name, userId, timeProvider.GetUtcNow());
        dbContext.Workspaces.Add(workspace);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new WorkspaceResponse(workspace.Id, workspace.Name, WorkspaceRole.Owner);
    }

    public async Task<Result<IReadOnlyList<WorkspaceMemberResponse>>> GetMembersAsync(
        Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        var workspace = await LoadWorkspaceAsync(workspaceId, cancellationToken);
        if (workspace is null)
        {
            return Result.Failure<IReadOnlyList<WorkspaceMemberResponse>>(WorkspaceNotFound(workspaceId));
        }

        if (!workspace.IsMember(userId))
        {
            return Result.Failure<IReadOnlyList<WorkspaceMemberResponse>>(NotAMember());
        }

        var memberUserIds = workspace.Members.Select(m => m.UserId).ToList();
        var users = await dbContext.Users
            .Where(u => memberUserIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        IReadOnlyList<WorkspaceMemberResponse> members = workspace.Members
            .OrderBy(m => m.JoinedAt)
            .Select(m => new WorkspaceMemberResponse(
                m.UserId,
                users[m.UserId].Email,
                users[m.UserId].DisplayName,
                m.Role))
            .ToList();

        return Result.Success(members);
    }

    public async Task<Result<WorkspaceMemberResponse>> AddMemberAsync(
        Guid workspaceId, Guid userId, AddMemberRequest request, CancellationToken cancellationToken)
    {
        var workspace = await LoadWorkspaceAsync(workspaceId, cancellationToken);
        if (workspace is null)
        {
            return Result.Failure<WorkspaceMemberResponse>(WorkspaceNotFound(workspaceId));
        }

        if (!workspace.IsOwner(userId))
        {
            return Result.Failure<WorkspaceMemberResponse>(
                Error.Forbidden("Only the workspace owner can add members."));
        }

        var email = User.NormalizeEmail(request.Email);
        var invitedUser = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (invitedUser is null)
        {
            return Result.Failure<WorkspaceMemberResponse>(
                Error.NotFound("No user is registered with this email address."));
        }

        if (!workspace.TryAddMember(invitedUser.Id, timeProvider.GetUtcNow()))
        {
            return Result.Failure<WorkspaceMemberResponse>(
                Error.Conflict("This user is already a member of the workspace."));
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(new WorkspaceMemberResponse(
            invitedUser.Id, invitedUser.Email, invitedUser.DisplayName, WorkspaceRole.Member));
    }

    public async Task<Result> RemoveMemberAsync(
        Guid workspaceId, Guid userId, Guid targetUserId, CancellationToken cancellationToken)
    {
        var workspace = await LoadWorkspaceAsync(workspaceId, cancellationToken);
        if (workspace is null)
        {
            return Result.Failure(WorkspaceNotFound(workspaceId));
        }

        if (!workspace.IsOwner(userId))
        {
            return Result.Failure(Error.Forbidden("Only the workspace owner can remove members."));
        }

        if (!workspace.TryRemoveMember(targetUserId, timeProvider.GetUtcNow()))
        {
            return Result.Failure(Error.Conflict("This member cannot be removed."));
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private Task<Workspace?> LoadWorkspaceAsync(Guid workspaceId, CancellationToken cancellationToken)
        => dbContext.Workspaces
            .Include(w => w.Members)
            .FirstOrDefaultAsync(w => w.Id == workspaceId, cancellationToken);

    private static Error WorkspaceNotFound(Guid id) => Error.NotFound($"Workspace '{id}' was not found.");

    private static Error NotAMember() => Error.Forbidden("You are not a member of this workspace.");
}
