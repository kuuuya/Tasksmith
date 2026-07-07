using FableTodo.Domain.Workspaces;
using FluentAssertions;

namespace FableTodo.UnitTests.Domain;

public class WorkspaceTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 7, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public void Create_作成者がOwnerとしてメンバーに追加される()
    {
        var workspace = Workspace.Create("開発チーム", OwnerId, Now);

        workspace.Name.Should().Be("開発チーム");
        workspace.Members.Should().ContainSingle();
        workspace.IsOwner(OwnerId).Should().BeTrue();
        workspace.IsMember(OwnerId).Should().BeTrue();
    }

    [Fact]
    public void Create_名前が空白_例外が発生する()
    {
        var act = () => Workspace.Create("  ", OwnerId, Now);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void TryAddMember_新しいユーザー_Memberロールで追加される()
    {
        var workspace = Workspace.Create("開発チーム", OwnerId, Now);
        var newUserId = Guid.NewGuid();

        var result = workspace.TryAddMember(newUserId, Now.AddHours(1));

        result.Should().BeTrue();
        workspace.IsMember(newUserId).Should().BeTrue();
        workspace.IsOwner(newUserId).Should().BeFalse();
    }

    [Fact]
    public void TryAddMember_既にメンバー_falseを返し重複しない()
    {
        var workspace = Workspace.Create("開発チーム", OwnerId, Now);
        var userId = Guid.NewGuid();
        workspace.TryAddMember(userId, Now);

        var result = workspace.TryAddMember(userId, Now.AddHours(1));

        result.Should().BeFalse();
        workspace.Members.Should().HaveCount(2);
    }

    [Fact]
    public void TryRemoveMember_一般メンバー_削除できる()
    {
        var workspace = Workspace.Create("開発チーム", OwnerId, Now);
        var userId = Guid.NewGuid();
        workspace.TryAddMember(userId, Now);

        var result = workspace.TryRemoveMember(userId, Now.AddHours(1));

        result.Should().BeTrue();
        workspace.IsMember(userId).Should().BeFalse();
    }

    [Fact]
    public void TryRemoveMember_Owner_削除できずfalseを返す()
    {
        var workspace = Workspace.Create("開発チーム", OwnerId, Now);

        var result = workspace.TryRemoveMember(OwnerId, Now.AddHours(1));

        result.Should().BeFalse();
        workspace.IsMember(OwnerId).Should().BeTrue();
    }

    [Fact]
    public void TryRemoveMember_メンバーでないユーザー_falseを返す()
    {
        var workspace = Workspace.Create("開発チーム", OwnerId, Now);

        var result = workspace.TryRemoveMember(Guid.NewGuid(), Now.AddHours(1));

        result.Should().BeFalse();
    }
}
