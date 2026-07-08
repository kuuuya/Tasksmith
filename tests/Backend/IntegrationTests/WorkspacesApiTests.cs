using System.Net;
using System.Net.Http.Json;
using Tasksmith.Application.Workspaces;
using Tasksmith.Domain.Workspaces;
using FluentAssertions;
using static Tasksmith.IntegrationTests.TestClientHelper;

namespace Tasksmith.IntegrationTests;

public class WorkspacesApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task CreateWorkspace_有効なリクエスト_Ownerとして作成される()
    {
        var (client, _, _) = await factory.RegisterUserAsync();

        var response = await client.PostAsJsonAsync(
            "/api/workspaces", new CreateWorkspaceRequest("開発チーム"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var workspace = await response.Content.ReadFromJsonAsync<WorkspaceResponse>(JsonOptions);
        workspace!.Name.Should().Be("開発チーム");
        workspace.MyRole.Should().Be(WorkspaceRole.Owner);
    }

    [Fact]
    public async Task AddMember_Ownerが登録済みユーザーを招待_メンバーに追加される()
    {
        var (ownerClient, _, workspaceId) = await factory.RegisterUserAsync("オーナー");
        var (_, memberAuth, _) = await factory.RegisterUserAsync("メンバー");

        var response = await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members", new AddMemberRequest(memberAuth.Email), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var members = await ownerClient.GetFromJsonAsync<List<WorkspaceMemberResponse>>(
            $"/api/workspaces/{workspaceId}/members", JsonOptions);
        members.Should().HaveCount(2);
        members!.Single(m => m.UserId == memberAuth.UserId).Role.Should().Be(WorkspaceRole.Member);
    }

    [Fact]
    public async Task AddMember_未登録のメール_404を返す()
    {
        var (ownerClient, _, workspaceId) = await factory.RegisterUserAsync();

        var response = await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members",
            new AddMemberRequest("unknown@example.com"),
            JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AddMember_Ownerでないメンバーが招待_403を返す()
    {
        var (ownerClient, _, workspaceId) = await factory.RegisterUserAsync("オーナー");
        var (memberClient, memberAuth, _) = await factory.RegisterUserAsync("メンバー");
        var (_, thirdAuth, _) = await factory.RegisterUserAsync("第三者");
        await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members", new AddMemberRequest(memberAuth.Email), JsonOptions);

        var response = await memberClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members", new AddMemberRequest(thirdAuth.Email), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AddMember_既にメンバー_409を返す()
    {
        var (ownerClient, _, workspaceId) = await factory.RegisterUserAsync();
        var (_, memberAuth, _) = await factory.RegisterUserAsync();
        await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members", new AddMemberRequest(memberAuth.Email), JsonOptions);

        var response = await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members", new AddMemberRequest(memberAuth.Email), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task RemoveMember_Ownerが一般メンバーを削除_204を返す()
    {
        var (ownerClient, _, workspaceId) = await factory.RegisterUserAsync();
        var (_, memberAuth, _) = await factory.RegisterUserAsync();
        await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members", new AddMemberRequest(memberAuth.Email), JsonOptions);

        var response = await ownerClient.DeleteAsync(
            $"/api/workspaces/{workspaceId}/members/{memberAuth.UserId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task RemoveMember_Owner自身を削除_409を返す()
    {
        var (ownerClient, ownerAuth, workspaceId) = await factory.RegisterUserAsync();

        var response = await ownerClient.DeleteAsync(
            $"/api/workspaces/{workspaceId}/members/{ownerAuth.UserId}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetMembers_非メンバー_403を返す()
    {
        var (_, _, workspaceId) = await factory.RegisterUserAsync();
        var (strangerClient, _, _) = await factory.RegisterUserAsync();

        var response = await strangerClient.GetAsync($"/api/workspaces/{workspaceId}/members");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
