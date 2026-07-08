using System.Net;
using System.Net.Http.Json;
using Tasksmith.Application.Activities;
using Tasksmith.Application.Notifications;
using Tasksmith.Application.Tasks;
using Tasksmith.Application.Workspaces;
using Tasksmith.Domain.Activities;
using FluentAssertions;
using static Tasksmith.IntegrationTests.TestClientHelper;
using TaskStatus = Tasksmith.Domain.Tasks.TaskStatus;

namespace Tasksmith.IntegrationTests;

public class ActivityAndNotificationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task タスク作成_アクティビティログに記録される()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync("アリス");

        await CreateTaskAsync(client, workspaceId, "ログ確認タスク");
        await factory.ProcessOutboxAsync();

        var activities = await client.GetFromJsonAsync<List<ActivityLogResponse>>(
            $"/api/workspaces/{workspaceId}/activities", JsonOptions);
        var entry = activities.Should().ContainSingle(a => a.TaskTitle == "ログ確認タスク").Subject;
        entry.Action.Should().Be(ActivityAction.TaskCreated);
        entry.ActorDisplayName.Should().Be("アリス");
    }

    [Fact]
    public async Task 状態変更_新旧の状態がアクティビティログに記録される()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var task = await CreateTaskAsync(client, workspaceId, "遷移ログタスク");

        await ChangeStatusAsync(client, workspaceId, task.Id, TaskStatus.InProgress);
        await factory.ProcessOutboxAsync();

        var activities = await client.GetFromJsonAsync<List<ActivityLogResponse>>(
            $"/api/workspaces/{workspaceId}/activities", JsonOptions);
        var entry = activities.Should()
            .ContainSingle(a => a.Action == ActivityAction.TaskStatusChanged).Subject;
        entry.OldStatus.Should().Be(TaskStatus.Todo);
        entry.NewStatus.Should().Be(TaskStatus.InProgress);
    }

    [Fact]
    public async Task タスク作成_他のメンバーに通知され本人には通知されない()
    {
        var (ownerClient, _, workspaceId) = await factory.RegisterUserAsync("アリス");
        var (memberClient, memberAuth, _) = await factory.RegisterUserAsync("ボブ");
        await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members", new AddMemberRequest(memberAuth.Email), JsonOptions);

        await CreateTaskAsync(ownerClient, workspaceId, "通知確認タスク");
        await factory.ProcessOutboxAsync();

        var memberNotifications = await memberClient.GetFromJsonAsync<List<NotificationResponse>>(
            "/api/notifications", JsonOptions);
        memberNotifications.Should().ContainSingle(n => n.Message.Contains("通知確認タスク"))
            .Which.Message.Should().Be("アリスが「通知確認タスク」を作成しました");

        var ownerNotifications = await ownerClient.GetFromJsonAsync<List<NotificationResponse>>(
            "/api/notifications", JsonOptions);
        ownerNotifications.Should().NotContain(n => n.Message.Contains("通知確認タスク"));
    }

    [Fact]
    public async Task タスク完了_他のメンバーに完了通知が届く()
    {
        var (ownerClient, _, workspaceId) = await factory.RegisterUserAsync("アリス");
        var (memberClient, memberAuth, _) = await factory.RegisterUserAsync("ボブ");
        await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members", new AddMemberRequest(memberAuth.Email), JsonOptions);
        var task = await CreateTaskAsync(ownerClient, workspaceId, "完了通知タスク");

        foreach (var next in new[] { TaskStatus.InProgress, TaskStatus.InReview, TaskStatus.Done })
        {
            await ChangeStatusAsync(ownerClient, workspaceId, task.Id, next);
        }

        await factory.ProcessOutboxAsync();
        var notifications = await memberClient.GetFromJsonAsync<List<NotificationResponse>>(
            "/api/notifications", JsonOptions);
        notifications.Should().ContainSingle(n => n.Message == "アリスが「完了通知タスク」を完了にしました");
        // 途中の遷移 (進行中・レビュー中) では通知されない
        notifications!.Count(n => n.Message.Contains("完了通知タスク")).Should().Be(2); // 作成 + 完了
    }

    [Fact]
    public async Task 通知の既読_本人がマークすると既読になる()
    {
        var (ownerClient, _, workspaceId) = await factory.RegisterUserAsync("アリス");
        var (memberClient, memberAuth, _) = await factory.RegisterUserAsync("ボブ");
        await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members", new AddMemberRequest(memberAuth.Email), JsonOptions);
        await CreateTaskAsync(ownerClient, workspaceId, "既読テスト");
        await factory.ProcessOutboxAsync();
        var notification = (await memberClient.GetFromJsonAsync<List<NotificationResponse>>(
            "/api/notifications", JsonOptions))!.Single(n => n.Message.Contains("既読テスト"));

        var response = await memberClient.PostAsync($"/api/notifications/{notification.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var updated = (await memberClient.GetFromJsonAsync<List<NotificationResponse>>(
            "/api/notifications", JsonOptions))!.Single(n => n.Id == notification.Id);
        updated.IsRead.Should().BeTrue();
    }

    [Fact]
    public async Task 通知の既読_他人の通知は404を返す()
    {
        var (ownerClient, _, workspaceId) = await factory.RegisterUserAsync("アリス");
        var (memberClient, memberAuth, _) = await factory.RegisterUserAsync("ボブ");
        var (strangerClient, _, _) = await factory.RegisterUserAsync("第三者");
        await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members", new AddMemberRequest(memberAuth.Email), JsonOptions);
        await CreateTaskAsync(ownerClient, workspaceId, "他人の通知");
        await factory.ProcessOutboxAsync();
        var notification = (await memberClient.GetFromJsonAsync<List<NotificationResponse>>(
            "/api/notifications", JsonOptions))!.Single(n => n.Message.Contains("他人の通知"));

        var response = await strangerClient.PostAsync($"/api/notifications/{notification.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task アクティビティ取得_非メンバー_403を返す()
    {
        var (_, _, workspaceId) = await factory.RegisterUserAsync();
        var (strangerClient, _, _) = await factory.RegisterUserAsync();

        var response = await strangerClient.GetAsync($"/api/workspaces/{workspaceId}/activities");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static async Task<TaskResponse> CreateTaskAsync(HttpClient client, Guid workspaceId, string title)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/tasks", new CreateTaskRequest(title, null, null), JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions))!;
    }

    private static async Task ChangeStatusAsync(
        HttpClient client, Guid workspaceId, Guid id, TaskStatus status)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/tasks/{id}/status",
            new ChangeTaskStatusRequest(status),
            JsonOptions);
        response.EnsureSuccessStatusCode();
    }
}
