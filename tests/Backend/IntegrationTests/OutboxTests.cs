using System.Net.Http.Json;
using FableTodo.Application.Notifications;
using FableTodo.Application.Tasks;
using FableTodo.Application.Workspaces;
using FableTodo.Infrastructure.Outbox;
using FableTodo.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static FableTodo.IntegrationTests.TestClientHelper;

namespace FableTodo.IntegrationTests;

public class OutboxTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task タスク作成_Outbox処理前は通知が届かず処理後に届く()
    {
        var (ownerClient, _, workspaceId) = await factory.RegisterUserAsync("アリス");
        var (memberClient, memberAuth, _) = await factory.RegisterUserAsync("ボブ");
        await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members", new AddMemberRequest(memberAuth.Email), JsonOptions);

        await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/tasks",
            new CreateTaskRequest("結果整合タスク", null, null),
            JsonOptions);

        // 処理前: タスクは即座に存在するが、通知はまだ届いていない (結果整合)
        var before = await memberClient.GetFromJsonAsync<List<NotificationResponse>>(
            "/api/notifications", JsonOptions);
        before.Should().NotContain(n => n.Message.Contains("結果整合タスク"));

        await factory.ProcessOutboxAsync();

        var after = await memberClient.GetFromJsonAsync<List<NotificationResponse>>(
            "/api/notifications", JsonOptions);
        after.Should().ContainSingle(n => n.Message.Contains("結果整合タスク"));
    }

    [Fact]
    public async Task タスク作成_Outboxメッセージが書き込まれ処理済みになる()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();

        await client.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/tasks",
            new CreateTaskRequest("Outbox確認タスク", null, null),
            JsonOptions);

        var pendingBefore = await CountPendingAsync();
        pendingBefore.Should().BeGreaterThan(0);

        await factory.ProcessOutboxAsync();

        (await CountPendingAsync()).Should().Be(0);
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var message = await dbContext.OutboxMessages
            .Where(m => m.Payload.Contains("Outbox確認タスク"))
            .SingleAsync();
        message.EventType.Should().Be("TaskCreatedEvent");
        message.ProcessedAt.Should().NotBeNull();
        message.Error.Should().BeNull();
    }

    [Fact]
    public async Task 不正なメッセージ_エラーが記録され他のメッセージは処理される()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();

        // ポイズンメッセージを直接投入する
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            dbContext.OutboxMessages.Add(OutboxMessage.Create(
                "UnknownEvent", "{}", DateTimeOffset.UtcNow.AddMinutes(-1)));
            await dbContext.SaveChangesAsync();
        }

        await client.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/tasks",
            new CreateTaskRequest("ポイズン後のタスク", null, null),
            JsonOptions);

        await factory.ProcessOutboxAsync();

        using var verifyScope = factory.Services.CreateScope();
        var verifyContext = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();

        var poison = await verifyContext.OutboxMessages.SingleAsync(m => m.EventType == "UnknownEvent");
        poison.Error.Should().Contain("Unknown domain event type");
        poison.ProcessedAt.Should().NotBeNull();

        var valid = await verifyContext.OutboxMessages
            .SingleAsync(m => m.Payload.Contains("ポイズン後のタスク"));
        valid.Error.Should().BeNull();
        valid.ProcessedAt.Should().NotBeNull();
    }

    private async Task<int> CountPendingAsync()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.OutboxMessages.CountAsync(m => m.ProcessedAt == null);
    }
}
