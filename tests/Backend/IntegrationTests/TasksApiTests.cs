using System.Net;
using System.Net.Http.Json;
using FableTodo.Application.Tasks;
using FluentAssertions;

namespace FableTodo.IntegrationTests;

public class TasksApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task PostTasks_有効なリクエスト_201と作成されたタスクを返す()
    {
        var request = new CreateTaskRequest("最初のタスク", "説明", null);

        var response = await _client.PostAsJsonAsync("/api/tasks", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<TaskResponse>();
        created.Should().NotBeNull();
        created.Title.Should().Be("最初のタスク");
        created.IsCompleted.Should().BeFalse();
        response.Headers.Location.Should().Be(new Uri($"/api/tasks/{created.Id}", UriKind.Relative));
    }

    [Fact]
    public async Task PostTasks_タイトルが空_400を返す()
    {
        var request = new CreateTaskRequest("", null, null);

        var response = await _client.PostAsJsonAsync("/api/tasks", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetTaskById_存在するタスク_200とタスクを返す()
    {
        var created = await CreateTaskAsync("取得テスト");

        var response = await _client.GetAsync($"/api/tasks/{created.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var task = await response.Content.ReadFromJsonAsync<TaskResponse>();
        task!.Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task GetTaskById_存在しないタスク_404を返す()
    {
        var response = await _client.GetAsync($"/api/tasks/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetTasks_複数タスク作成後_一覧に含まれる()
    {
        var first = await CreateTaskAsync("一覧テスト1");
        var second = await CreateTaskAsync("一覧テスト2");

        var tasks = await _client.GetFromJsonAsync<List<TaskResponse>>("/api/tasks");

        tasks.Should().NotBeNull();
        tasks.Select(t => t.Id).Should().Contain([first.Id, second.Id]);
    }

    [Fact]
    public async Task PutTask_有効なリクエスト_200と更新後のタスクを返す()
    {
        var created = await CreateTaskAsync("更新前");
        var request = new UpdateTaskRequest("更新後", "説明を追加", null);

        var response = await _client.PutAsJsonAsync($"/api/tasks/{created.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<TaskResponse>();
        updated!.Title.Should().Be("更新後");
        updated.Description.Should().Be("説明を追加");
    }

    [Fact]
    public async Task PutTask_存在しないタスク_404を返す()
    {
        var request = new UpdateTaskRequest("更新後", null, null);

        var response = await _client.PutAsJsonAsync($"/api/tasks/{Guid.NewGuid()}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CompleteTask_未完了のタスク_完了状態になる()
    {
        var created = await CreateTaskAsync("完了テスト");

        var response = await _client.PostAsync($"/api/tasks/{created.Id}/complete", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var completed = await response.Content.ReadFromJsonAsync<TaskResponse>();
        completed!.IsCompleted.Should().BeTrue();
    }

    [Fact]
    public async Task ReopenTask_完了済みのタスク_未完了に戻る()
    {
        var created = await CreateTaskAsync("再開テスト");
        await _client.PostAsync($"/api/tasks/{created.Id}/complete", null);

        var response = await _client.PostAsync($"/api/tasks/{created.Id}/reopen", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var reopened = await response.Content.ReadFromJsonAsync<TaskResponse>();
        reopened!.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteTask_存在するタスク_204を返し取得できなくなる()
    {
        var created = await CreateTaskAsync("削除テスト");

        var deleteResponse = await _client.DeleteAsync($"/api/tasks/{created.Id}");
        var getResponse = await _client.GetAsync($"/api/tasks/{created.Id}");

        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteTask_存在しないタスク_404を返す()
    {
        var response = await _client.DeleteAsync($"/api/tasks/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<TaskResponse> CreateTaskAsync(string title)
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest(title, null, null));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskResponse>())!;
    }
}
