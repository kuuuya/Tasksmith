using FableTodo.Application.Abstractions;
using FableTodo.Application.Tasks;
using FableTodo.Domain.Tasks;
using FableTodo.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskStatus = FableTodo.Domain.Tasks.TaskStatus;

namespace FableTodo.IntegrationTests;

public sealed class ReminderServiceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 7, 7, 12, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private AppDbContext _dbContext = null!;
    private RecordingNotifier _notifier = null!;
    private ReminderService _service = null!;
    private Guid _workspaceId;
    private Guid _userId;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        _dbContext = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        await _dbContext.Database.EnsureCreatedAsync();

        // タスクの FK 制約を満たすためのユーザーとワークスペース
        var user = FableTodo.Domain.Users.User.Create("reminder@example.com", "テスト", "hash", Now.AddDays(-3));
        var workspace = FableTodo.Domain.Workspaces.Workspace.Create("テスト", user.Id, Now.AddDays(-3));
        _dbContext.Users.Add(user);
        _dbContext.Workspaces.Add(workspace);
        await _dbContext.SaveChangesAsync(CancellationToken.None);
        _userId = user.Id;
        _workspaceId = workspace.Id;

        _notifier = new RecordingNotifier();
        _service = new ReminderService(_dbContext, _notifier, new FixedTimeProvider(Now));
    }

    public async Task DisposeAsync()
    {
        await _dbContext.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task SendDueReminders_期限が24時間以内のタスク_通知され送信済みになる()
    {
        var task = await AddTaskAsync("もうすぐ期限", dueDate: Now.AddHours(3));

        var sentCount = await _service.SendDueRemindersAsync(CancellationToken.None);

        sentCount.Should().Be(1);
        _notifier.NotifiedTaskIds.Should().ContainSingle().Which.Should().Be(task.Id);
        (await ReloadAsync(task.Id)).ReminderSentAt.Should().Be(Now);
    }

    [Fact]
    public async Task SendDueReminders_期限超過のタスク_通知される()
    {
        await AddTaskAsync("期限切れ", dueDate: Now.AddDays(-1));

        var sentCount = await _service.SendDueRemindersAsync(CancellationToken.None);

        sentCount.Should().Be(1);
    }

    [Fact]
    public async Task SendDueReminders_期限が24時間より先のタスク_通知されない()
    {
        await AddTaskAsync("まだ先", dueDate: Now.AddDays(3));

        var sentCount = await _service.SendDueRemindersAsync(CancellationToken.None);

        sentCount.Should().Be(0);
        _notifier.NotifiedTaskIds.Should().BeEmpty();
    }

    [Fact]
    public async Task SendDueReminders_完了済みのタスク_通知されない()
    {
        var task = await AddTaskAsync("完了済み", dueDate: Now.AddHours(3));
        task.TryChangeStatus(TaskStatus.InProgress, _userId, Now);
        task.TryChangeStatus(TaskStatus.InReview, _userId, Now);
        task.TryChangeStatus(TaskStatus.Done, _userId, Now);
        await _dbContext.SaveChangesAsync(CancellationToken.None);

        var sentCount = await _service.SendDueRemindersAsync(CancellationToken.None);

        sentCount.Should().Be(0);
    }

    [Fact]
    public async Task SendDueReminders_期限なしのタスク_通知されない()
    {
        await AddTaskAsync("期限なし", dueDate: null);

        var sentCount = await _service.SendDueRemindersAsync(CancellationToken.None);

        sentCount.Should().Be(0);
    }

    [Fact]
    public async Task SendDueReminders_2回実行_同じタスクに二重送信されない()
    {
        await AddTaskAsync("もうすぐ期限", dueDate: Now.AddHours(3));

        var firstRun = await _service.SendDueRemindersAsync(CancellationToken.None);
        var secondRun = await _service.SendDueRemindersAsync(CancellationToken.None);

        firstRun.Should().Be(1);
        secondRun.Should().Be(0);
        _notifier.NotifiedTaskIds.Should().HaveCount(1);
    }

    private async Task<TaskItem> AddTaskAsync(string title, DateTimeOffset? dueDate)
    {
        var task = TaskItem.Create(_workspaceId, _userId, title, null, dueDate, RecurrenceType.None, Now.AddDays(-2));
        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync(CancellationToken.None);
        return task;
    }

    private async Task<TaskItem> ReloadAsync(Guid id)
        => await _dbContext.Tasks.AsNoTracking().FirstAsync(t => t.Id == id);

    private sealed class RecordingNotifier : IReminderNotifier
    {
        public List<Guid> NotifiedTaskIds { get; } = [];

        public Task NotifyDueSoonAsync(TaskItem task, CancellationToken cancellationToken)
        {
            NotifiedTaskIds.Add(task.Id);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
