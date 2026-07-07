namespace FableTodo.Domain.Workspaces;

public sealed class WorkspaceMember
{
    public Guid WorkspaceId { get; private set; }
    public Guid UserId { get; private set; }
    public WorkspaceRole Role { get; private set; }
    public DateTimeOffset JoinedAt { get; private set; }

    private WorkspaceMember()
    {
        // EF Core 用
    }

    internal static WorkspaceMember Create(Guid workspaceId, Guid userId, WorkspaceRole role, DateTimeOffset now)
        => new()
        {
            WorkspaceId = workspaceId,
            UserId = userId,
            Role = role,
            JoinedAt = now,
        };
}
