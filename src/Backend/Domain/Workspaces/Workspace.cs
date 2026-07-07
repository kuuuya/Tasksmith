namespace FableTodo.Domain.Workspaces;

/// <summary>
/// ワークスペース集約。メンバーシップの不変条件(重複禁止・Owner削除不可)をここで守る。
/// タスクはこの集約に含めず WorkspaceId で参照する (ADR 0004)。
/// </summary>
public sealed class Workspace
{
    public const int NameMaxLength = 100;

    private readonly List<WorkspaceMember> _members = [];

    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<WorkspaceMember> Members => _members.AsReadOnly();

    private Workspace()
    {
        // EF Core 用
    }

    public static Workspace Create(string name, Guid ownerUserId, DateTimeOffset now)
    {
        var workspace = new Workspace
        {
            Id = Guid.NewGuid(),
            Name = ValidateName(name),
            CreatedAt = now,
            UpdatedAt = now,
        };

        workspace._members.Add(WorkspaceMember.Create(workspace.Id, ownerUserId, WorkspaceRole.Owner, now));
        return workspace;
    }

    public bool IsMember(Guid userId) => _members.Any(m => m.UserId == userId);

    public bool IsOwner(Guid userId)
        => _members.Any(m => m.UserId == userId && m.Role == WorkspaceRole.Owner);

    /// <summary>メンバーを追加する。既にメンバーの場合は false を返す。</summary>
    public bool TryAddMember(Guid userId, DateTimeOffset now)
    {
        if (IsMember(userId))
        {
            return false;
        }

        _members.Add(WorkspaceMember.Create(Id, userId, WorkspaceRole.Member, now));
        UpdatedAt = now;
        return true;
    }

    /// <summary>メンバーを外す。Owner は外せない(ワークスペースが所有者を失うため)。</summary>
    public bool TryRemoveMember(Guid userId, DateTimeOffset now)
    {
        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null || member.Role == WorkspaceRole.Owner)
        {
            return false;
        }

        _members.Remove(member);
        UpdatedAt = now;
        return true;
    }

    private static string ValidateName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new ArgumentException($"Name must be {NameMaxLength} characters or fewer.", nameof(name));
        }

        return trimmed;
    }
}
