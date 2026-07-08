namespace Tasksmith.Application.Workspaces;

/// <summary>
/// Workspaces モジュールが他モジュールへ公開するインターフェース。
/// Tasks モジュールはこれ経由でメンバーシップを確認し、WorkspaceMember を直接クエリしない (ADR 0004)。
/// </summary>
public interface IWorkspaceAccess
{
    Task<bool> IsMemberAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> GetMemberUserIdsAsync(Guid workspaceId, CancellationToken cancellationToken);
}
