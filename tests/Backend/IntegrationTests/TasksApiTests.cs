using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FableTodo.Application.Tasks;
using FableTodo.Domain.Tasks;
using FluentAssertions;
using TaskStatus = FableTodo.Domain.Tasks.TaskStatus;

namespace FableTodo.IntegrationTests;

public class TasksApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // API と同じ enum シリアライズ設定 (camelCase 文字列)
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task PostTasks_有効なリクエスト_201と作成されたタスクを返す()
    {
        var request = new CreateTaskRequest("最初のタスク", "説明", null);

        var response = await _client.PostAsJsonAsync("/api/tasks", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions);
        created.Should().NotBeNull();
        created.Title.Should().Be("最初のタスク");
        created.Status.Should().Be(TaskStatus.Todo);
        response.Headers.Location.Should().Be(new Uri($"/api/tasks/{created.Id}", UriKind.Relative));
    }

    [Fact]
    public async Task PostTasks_タイトルが空_400を返す()
    {
        var request = new CreateTaskRequest("", null, null);

        var response = await _client.PostAsJsonAsync("/api/tasks", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetTaskById_存在するタスク_200とタスクを返す()
    {
        var created = await CreateTaskAsync("取得テスト");

        var response = await _client.GetAsync($"/api/tasks/{created.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var task = await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions);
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

        var tasks = await _client.GetFromJsonAsync<List<TaskResponse>>("/api/tasks", JsonOptions);

        tasks.Should().NotBeNull();
        tasks.Select(t => t.Id).Should().Contain([first.Id, second.Id]);
    }

    [Fact]
    public async Task PutTask_有効なリクエスト_200と更新後のタスクを返す()
    {
        var created = await CreateTaskAsync("更新前");
        var request = new UpdateTaskRequest("更新後", "説明を追加", null);

        var response = await _client.PutAsJsonAsync($"/api/tasks/{created.Id}", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions);
        updated!.Title.Should().Be("更新後");
        updated.Description.Should().Be("説明を追加");
    }

    [Fact]
    public async Task PutTask_存在しないタスク_404を返す()
    {
        var request = new UpdateTaskRequest("更新後", null, null);

        var response = await _client.PutAsJsonAsync($"/api/tasks/{Guid.NewGuid()}", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ChangeStatus_許可された遷移_200と更新後のタスクを返す()
    {
        var created = await CreateTaskAsync("遷移テスト");

        var response = await ChangeStatusAsync(created.Id, TaskStatus.InProgress);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions);
        updated!.Status.Should().Be(TaskStatus.InProgress);
    }

    [Fact]
    public async Task ChangeStatus_ワークフロー全体_TodoからDoneまで遷移できる()
    {
        var created = await CreateTaskAsync("全体遷移テスト");

        foreach (var next in new[] { TaskStatus.InProgress, TaskStatus.InReview, TaskStatus.Done })
        {
            var response = await ChangeStatusAsync(created.Id, next);
            response.StatusCode.Should().Be(HttpStatusCode.OK, $"{next} への遷移は許可されているはず");
        }

        var final = await _client.GetFromJsonAsync<TaskResponse>($"/api/tasks/{created.Id}", JsonOptions);
        final!.Status.Should().Be(TaskStatus.Done);
    }

    [Fact]
    public async Task ChangeStatus_許可されない遷移_409を返し状態が変わらない()
    {
        var created = await CreateTaskAsync("不正遷移テスト");

        var response = await ChangeStatusAsync(created.Id, TaskStatus.Done);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var task = await _client.GetFromJsonAsync<TaskResponse>($"/api/tasks/{created.Id}", JsonOptions);
        task!.Status.Should().Be(TaskStatus.Todo);
    }

    [Fact]
    public async Task ChangeStatus_不正なステータス文字列_400を返す()
    {
        var created = await CreateTaskAsync("不正値テスト");

        var response = await _client.PostAsJsonAsync(
            $"/api/tasks/{created.Id}/status", new { status = "unknown" }, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostTasks_繰り返しありで期限なし_400を返す()
    {
        var request = new CreateTaskRequest("繰り返し", null, null, RecurrenceType.Weekly);

        var response = await _client.PostAsJsonAsync("/api/tasks", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ChangeStatus_繰り返しタスクを完了_次回タスクが生成される()
    {
        var dueDate = new DateTimeOffset(2026, 7, 10, 0, 0, 0, TimeSpan.Zero);
        var createResponse = await _client.PostAsJsonAsync(
            "/api/tasks", new CreateTaskRequest("週次レビュー", null, dueDate, RecurrenceType.Weekly), JsonOptions);
        var created = (await createResponse.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions))!;

        foreach (var next in new[] { TaskStatus.InProgress, TaskStatus.InReview, TaskStatus.Done })
        {
            (await ChangeStatusAsync(created.Id, next)).EnsureSuccessStatusCode();
        }

        var tasks = await _client.GetFromJsonAsync<List<TaskResponse>>("/api/tasks", JsonOptions);
        var occurrences = tasks!.Where(t => t.Title == "週次レビュー").ToList();
        occurrences.Should().HaveCount(2);

        var nextOccurrence = occurrences.Single(t => t.Id != created.Id);
        nextOccurrence.Status.Should().Be(TaskStatus.Todo);
        nextOccurrence.DueDate.Should().Be(dueDate.AddDays(7));
        nextOccurrence.Recurrence.Should().Be(RecurrenceType.Weekly);
    }

    [Fact]
    public async Task ChangeStatus_繰り返しなしのタスクを完了_次回タスクは生成されない()
    {
        var created = await CreateTaskAsync("単発タスク");

        foreach (var next in new[] { TaskStatus.InProgress, TaskStatus.InReview, TaskStatus.Done })
        {
            (await ChangeStatusAsync(created.Id, next)).EnsureSuccessStatusCode();
        }

        var tasks = await _client.GetFromJsonAsync<List<TaskResponse>>("/api/tasks", JsonOptions);
        tasks!.Where(t => t.Title == "単発タスク").Should().HaveCount(1);
    }

    [Fact]
    public async Task ChangeStatus_存在しないタスク_404を返す()
    {
        var response = await ChangeStatusAsync(Guid.NewGuid(), TaskStatus.InProgress);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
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
        var response = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest(title, null, null), JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions))!;
    }

    private Task<HttpResponseMessage> ChangeStatusAsync(Guid id, TaskStatus status)
        => _client.PostAsJsonAsync($"/api/tasks/{id}/status", new ChangeTaskStatusRequest(status), JsonOptions);
}
