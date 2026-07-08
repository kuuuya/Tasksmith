using Tasksmith.Domain.Workspaces;

namespace Tasksmith.Application.Workspaces;

public sealed record CreateWorkspaceRequest(string Name);

public sealed record AddMemberRequest(string Email);

public sealed record WorkspaceResponse(Guid Id, string Name, WorkspaceRole MyRole);

public sealed record WorkspaceMemberResponse(Guid UserId, string Email, string DisplayName, WorkspaceRole Role);
