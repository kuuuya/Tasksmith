using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tasksmith.Application.Auth;
using Tasksmith.Application.Workspaces;
using Tasksmith.Infrastructure.Outbox;
using Microsoft.Extensions.DependencyInjection;

namespace Tasksmith.IntegrationTests;

public static class TestClientHelper
{
    // API と同じ enum シリアライズ設定 (camelCase 文字列)
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>ユニークなユーザーを登録し、認証済みクライアントと個人ワークスペース ID を返す。</summary>
    public static async Task<(HttpClient Client, AuthResponse Auth, Guid WorkspaceId)> RegisterUserAsync(
        this ApiFactory factory, string displayName = "テストユーザー")
    {
        var client = factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.com";

        var response = await client.PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest(email, displayName, "password-123"), JsonOptions);
        response.EnsureSuccessStatusCode();
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions))!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var workspaces = await client.GetFromJsonAsync<List<WorkspaceResponse>>("/api/workspaces", JsonOptions);
        return (client, auth, workspaces![0].Id);
    }

    /// <summary>
    /// テストでは OutboxBackgroundService を無効化しているため、
    /// Outbox の処理はこのヘルパーで明示的に実行する (ADR 0005)。
    /// </summary>
    public static async Task<int> ProcessOutboxAsync(this ApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<OutboxProcessor>();
        return await processor.ProcessPendingAsync(CancellationToken.None);
    }
}
