using System.Net;
using System.Net.Http.Json;
using FableTodo.Application.Auth;
using FluentAssertions;
using static FableTodo.IntegrationTests.TestClientHelper;

namespace FableTodo.IntegrationTests;

public class AuthApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Register_有効なリクエスト_トークンと個人ワークスペースが作られる()
    {
        var (client, auth, workspaceId) = await factory.RegisterUserAsync("新規ユーザー");

        auth.Token.Should().NotBeNullOrWhiteSpace();
        auth.DisplayName.Should().Be("新規ユーザー");
        workspaceId.Should().NotBeEmpty();
        client.Dispose();
    }

    [Fact]
    public async Task Register_登録済みのメール_409を返す()
    {
        var client = factory.CreateClient();
        var email = $"dup-{Guid.NewGuid():N}@example.com";
        var request = new RegisterRequest(email, "ユーザー", "password-123");

        (await client.PostAsJsonAsync("/api/auth/register", request, JsonOptions)).EnsureSuccessStatusCode();
        var second = await client.PostAsJsonAsync("/api/auth/register", request, JsonOptions);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_短すぎるパスワード_400を返す()
    {
        var client = factory.CreateClient();
        var request = new RegisterRequest($"p-{Guid.NewGuid():N}@example.com", "ユーザー", "short");

        var response = await client.PostAsJsonAsync("/api/auth/register", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_正しい資格情報_トークンを返す()
    {
        var client = factory.CreateClient();
        var email = $"login-{Guid.NewGuid():N}@example.com";
        await client.PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest(email, "ユーザー", "password-123"), JsonOptions);

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(email, "password-123"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        auth!.Token.Should().NotBeNullOrWhiteSpace();
        auth.Email.Should().Be(email);
    }

    [Fact]
    public async Task Login_間違ったパスワード_401を返す()
    {
        var client = factory.CreateClient();
        var email = $"wrong-{Guid.NewGuid():N}@example.com";
        await client.PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest(email, "ユーザー", "password-123"), JsonOptions);

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(email, "wrong-password"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_存在しないユーザー_401を返す()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest("nobody@example.com", "password-123"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Workspaces_未認証_401を返す()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/workspaces");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
