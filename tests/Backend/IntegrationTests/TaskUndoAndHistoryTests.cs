using System.Net;
using System.Net.Http.Json;
using FableTodo.Application.Audit;
using FableTodo.Application.Common.Events;
using FableTodo.Application.Tasks;
using FableTodo.Domain.Tasks;
using FableTodo.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static FableTodo.IntegrationTests.TestClientHelper;
using TaskStatus = FableTodo.Domain.Tasks.TaskStatus;

namespace FableTodo.IntegrationTests;

public class TaskUndoAndHistoryTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Undo_状態変更_ワークフローが禁じる後退でも元に戻る()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var task = await CreateTaskAsync(client, workspaceId, "状態Undo");
        foreach (var next in new[] { TaskStatus.InProgress, TaskStatus.InReview, TaskStatus.Done })
        {
            await ChangeStatusAsync(client, workspaceId, task.Id, next);
        }

        var response = await UndoAsync(client, workspaceId, task.Id);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var undo = await response.Content.ReadFromJsonAsync<UndoResponse>(JsonOptions);
        undo!.UndoneEventType.Should().Be("TaskStatusChangedEvent");
        // Done → InReview は前進遷移としては 409 だが、Undo では戻せる
        undo.Task!.Status.Should().Be(TaskStatus.InReview);
    }

    [Fact]
    public async Task Undo_更新_旧値に戻る()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var task = await CreateTaskAsync(client, workspaceId, "更新Undo前");
        await client.PutAsJsonAsync(
            $"/api/workspaces/{workspaceId}/tasks/{task.Id}",
            new UpdateTaskRequest("更新Undo後", "説明を追加", null),
            JsonOptions);

        var response = await UndoAsync(client, workspaceId, task.Id);

        var undo = await response.Content.ReadFromJsonAsync<UndoResponse>(JsonOptions);
        undo!.UndoneEventType.Should().Be("TaskUpdatedEvent");
        undo.Task!.Title.Should().Be("更新Undo前");
        undo.Task.Description.Should().BeNull();
    }

    [Fact]
    public async Task Undo_削除_同じIdで復元される()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var task = await CreateTaskAsync(client, workspaceId, "削除Undo");
        await ChangeStatusAsync(client, workspaceId, task.Id, TaskStatus.InProgress);
        await client.DeleteAsync($"/api/workspaces/{workspaceId}/tasks/{task.Id}");

        var response = await UndoAsync(client, workspaceId, task.Id);

        var undo = await response.Content.ReadFromJsonAsync<UndoResponse>(JsonOptions);
        undo!.UndoneEventType.Should().Be("TaskDeletedEvent");
        undo.Task!.Id.Should().Be(task.Id);
        undo.Task.Title.Should().Be("削除Undo");
        undo.Task.Status.Should().Be(TaskStatus.InProgress); // 削除時点の状態で復元

        var restored = await client.GetAsync($"/api/workspaces/{workspaceId}/tasks/{task.Id}");
        restored.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Undo_作成_タスクが削除される()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var task = await CreateTaskAsync(client, workspaceId, "作成Undo");

        var response = await UndoAsync(client, workspaceId, task.Id);

        var undo = await response.Content.ReadFromJsonAsync<UndoResponse>(JsonOptions);
        undo!.UndoneEventType.Should().Be("TaskCreatedEvent");
        undo.Task.Should().BeNull();

        var deleted = await client.GetAsync($"/api/workspaces/{workspaceId}/tasks/{task.Id}");
        deleted.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Undo_2回実行_UndoのUndoはRedoになる()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var task = await CreateTaskAsync(client, workspaceId, "Redo確認");
        await ChangeStatusAsync(client, workspaceId, task.Id, TaskStatus.InProgress);

        await UndoAsync(client, workspaceId, task.Id); // InProgress → Todo
        var second = await UndoAsync(client, workspaceId, task.Id); // Todo → InProgress (Redo)

        var undo = await second.Content.ReadFromJsonAsync<UndoResponse>(JsonOptions);
        undo!.Task!.Status.Should().Be(TaskStatus.InProgress);
    }

    [Fact]
    public async Task Undo_履歴のないタスク_404を返す()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();

        var response = await UndoAsync(client, workspaceId, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Undo_非メンバー_403を返す()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var task = await CreateTaskAsync(client, workspaceId, "他人のタスク");
        var (strangerClient, _, _) = await factory.RegisterUserAsync();

        var response = await UndoAsync(strangerClient, workspaceId, task.Id);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task History_一連の操作_全操作が操作者付きで記録される()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync("アリス");
        var task = await CreateTaskAsync(client, workspaceId, "履歴確認");
        await client.PutAsJsonAsync(
            $"/api/workspaces/{workspaceId}/tasks/{task.Id}",
            new UpdateTaskRequest("履歴確認・改", null, null),
            JsonOptions);
        await ChangeStatusAsync(client, workspaceId, task.Id, TaskStatus.InProgress);

        var history = await client.GetFromJsonAsync<List<TaskHistoryEntryResponse>>(
            $"/api/workspaces/{workspaceId}/tasks/{task.Id}/history", JsonOptions);

        history.Should().HaveCount(3);
        history!.Select(h => h.EventType).Should().ContainInOrder(
            "TaskStatusChangedEvent", "TaskUpdatedEvent", "TaskCreatedEvent"); // 新しい順
        history.Should().OnlyContain(h => h.ActorDisplayName == "アリス");
        history.Single(h => h.EventType == "TaskUpdatedEvent").Summary
            .Should().Contain("「履歴確認」→「履歴確認・改」");
    }

    [Fact]
    public async Task History_削除済みタスク_履歴は参照できる()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var task = await CreateTaskAsync(client, workspaceId, "削除後の履歴");
        await client.DeleteAsync($"/api/workspaces/{workspaceId}/tasks/{task.Id}");

        var history = await client.GetFromJsonAsync<List<TaskHistoryEntryResponse>>(
            $"/api/workspaces/{workspaceId}/tasks/{task.Id}/history", JsonOptions);

        history.Should().HaveCount(2);
        history![0].EventType.Should().Be("TaskDeletedEvent");
    }

    [Fact]
    public async Task Replay_一連の操作後_監査イベントの再生結果が現在のDB状態と一致する()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var task = await CreateTaskAsync(client, workspaceId, "リプレイ検証");
        await client.PutAsJsonAsync(
            $"/api/workspaces/{workspaceId}/tasks/{task.Id}",
            new UpdateTaskRequest("リプレイ検証・改", "説明", null, RecurrenceType.None),
            JsonOptions);
        await ChangeStatusAsync(client, workspaceId, task.Id, TaskStatus.InProgress);
        await UndoAsync(client, workspaceId, task.Id); // Undo も監査イベントとして再生対象になる

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var serializer = scope.ServiceProvider.GetRequiredService<DomainEventJsonSerializer>();

        var events = (await dbContext.TaskAuditEvents
                .Where(a => a.TaskId == task.Id)
                .OrderBy(a => a.Id)
                .ToListAsync())
            .Select(a => (ITaskEvent)serializer.Deserialize(a.EventType, a.Payload));

        var replayed = TaskReplay.Replay(events);
        var current = await dbContext.Tasks.AsNoTracking().SingleAsync(t => t.Id == task.Id);

        replayed.Should().NotBeNull();
        replayed.IsDeleted.Should().BeFalse();
        replayed.Title.Should().Be(current.Title);
        replayed.Description.Should().Be(current.Description);
        replayed.DueDate.Should().Be(current.DueDate);
        replayed.Recurrence.Should().Be(current.Recurrence);
        replayed.Status.Should().Be(current.Status);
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

    private static Task<HttpResponseMessage> UndoAsync(HttpClient client, Guid workspaceId, Guid id)
        => client.PostAsync($"/api/workspaces/{workspaceId}/tasks/{id}/undo", null);
}
