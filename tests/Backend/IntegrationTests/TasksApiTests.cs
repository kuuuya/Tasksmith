using System.Net;
using System.Net.Http.Json;
using FableTodo.Application.Tasks;
using FableTodo.Domain.Tasks;
using FluentAssertions;
using static FableTodo.IntegrationTests.TestClientHelper;
using TaskStatus = FableTodo.Domain.Tasks.TaskStatus;

namespace FableTodo.IntegrationTests;

public class TasksApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task PostTasks_有効なリクエスト_201と作成されたタスクを返す()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var request = new CreateTaskRequest("最初のタスク", "説明", null);

        var response = await client.PostAsJsonAsync(TasksPath(workspaceId), request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions);
        created.Should().NotBeNull();
        created.Title.Should().Be("最初のタスク");
        created.Status.Should().Be(TaskStatus.Todo);
    }

    [Fact]
    public async Task PostTasks_タイトルが空_400を返す()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();

        var response = await client.PostAsJsonAsync(
            TasksPath(workspaceId), new CreateTaskRequest("", null, null), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostTasks_繰り返しありで期限なし_400を返す()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();

        var response = await client.PostAsJsonAsync(
            TasksPath(workspaceId),
            new CreateTaskRequest("繰り返し", null, null, RecurrenceType.Weekly),
            JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetTasks_非メンバーのワークスペース_403を返す()
    {
        var (_, _, workspaceId) = await factory.RegisterUserAsync();
        var (strangerClient, _, _) = await factory.RegisterUserAsync();

        var response = await strangerClient.GetAsync(TasksPath(workspaceId));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetTasks_メンバーに追加されたユーザー_タスクが見える()
    {
        var (ownerClient, _, workspaceId) = await factory.RegisterUserAsync("オーナー");
        var (memberClient, memberAuth, _) = await factory.RegisterUserAsync("メンバー");
        await CreateTaskAsync(ownerClient, workspaceId, "共有タスク");
        await ownerClient.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/members",
            new FableTodo.Application.Workspaces.AddMemberRequest(memberAuth.Email),
            JsonOptions);

        var tasks = await memberClient.GetFromJsonAsync<List<TaskResponse>>(TasksPath(workspaceId), JsonOptions);

        tasks.Should().ContainSingle(t => t.Title == "共有タスク");
    }

    [Fact]
    public async Task GetTaskById_存在するタスク_200とタスクを返す()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var created = await CreateTaskAsync(client, workspaceId, "取得テスト");

        var response = await client.GetAsync($"{TasksPath(workspaceId)}/{created.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var task = await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions);
        task!.Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task GetTaskById_存在しないタスク_404を返す()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();

        var response = await client.GetAsync($"{TasksPath(workspaceId)}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetTasks_複数タスク作成後_一覧に含まれる()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var first = await CreateTaskAsync(client, workspaceId, "一覧テスト1");
        var second = await CreateTaskAsync(client, workspaceId, "一覧テスト2");

        var tasks = await client.GetFromJsonAsync<List<TaskResponse>>(TasksPath(workspaceId), JsonOptions);

        tasks!.Select(t => t.Id).Should().Contain([first.Id, second.Id]);
    }

    [Fact]
    public async Task PutTask_有効なリクエスト_200と更新後のタスクを返す()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var created = await CreateTaskAsync(client, workspaceId, "更新前");
        var request = new UpdateTaskRequest("更新後", "説明を追加", null);

        var response = await client.PutAsJsonAsync(
            $"{TasksPath(workspaceId)}/{created.Id}", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions);
        updated!.Title.Should().Be("更新後");
    }

    [Fact]
    public async Task ChangeStatus_許可された遷移_200と更新後のタスクを返す()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var created = await CreateTaskAsync(client, workspaceId, "遷移テスト");

        var response = await ChangeStatusAsync(client, workspaceId, created.Id, TaskStatus.InProgress);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions);
        updated!.Status.Should().Be(TaskStatus.InProgress);
    }

    [Fact]
    public async Task ChangeStatus_許可されない遷移_409を返し状態が変わらない()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var created = await CreateTaskAsync(client, workspaceId, "不正遷移テスト");

        var response = await ChangeStatusAsync(client, workspaceId, created.Id, TaskStatus.Done);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ChangeStatus_繰り返しタスクを完了_次回タスクが生成される()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var dueDate = new DateTimeOffset(2026, 7, 10, 0, 0, 0, TimeSpan.Zero);
        var createResponse = await client.PostAsJsonAsync(
            TasksPath(workspaceId),
            new CreateTaskRequest("週次レビュー", null, dueDate, RecurrenceType.Weekly),
            JsonOptions);
        var created = (await createResponse.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions))!;

        foreach (var next in new[] { TaskStatus.InProgress, TaskStatus.InReview, TaskStatus.Done })
        {
            (await ChangeStatusAsync(client, workspaceId, created.Id, next)).EnsureSuccessStatusCode();
        }

        var tasks = await client.GetFromJsonAsync<List<TaskResponse>>(TasksPath(workspaceId), JsonOptions);
        var occurrences = tasks!.Where(t => t.Title == "週次レビュー").ToList();
        occurrences.Should().HaveCount(2);
        occurrences.Single(t => t.Id != created.Id).DueDate.Should().Be(dueDate.AddDays(7));
    }

    [Fact]
    public async Task DeleteTask_存在するタスク_204を返し取得できなくなる()
    {
        var (client, _, workspaceId) = await factory.RegisterUserAsync();
        var created = await CreateTaskAsync(client, workspaceId, "削除テスト");

        var deleteResponse = await client.DeleteAsync($"{TasksPath(workspaceId)}/{created.Id}");
        var getResponse = await client.GetAsync($"{TasksPath(workspaceId)}/{created.Id}");

        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static string TasksPath(Guid workspaceId) => $"/api/workspaces/{workspaceId}/tasks";

    private static async Task<TaskResponse> CreateTaskAsync(HttpClient client, Guid workspaceId, string title)
    {
        var response = await client.PostAsJsonAsync(
            TasksPath(workspaceId), new CreateTaskRequest(title, null, null), JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions))!;
    }

    private static Task<HttpResponseMessage> ChangeStatusAsync(
        HttpClient client, Guid workspaceId, Guid id, TaskStatus status)
        => client.PostAsJsonAsync(
            $"{TasksPath(workspaceId)}/{id}/status", new ChangeTaskStatusRequest(status), JsonOptions);
}
