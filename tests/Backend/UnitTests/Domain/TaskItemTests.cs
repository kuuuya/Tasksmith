using FableTodo.Domain.Tasks;
using FluentAssertions;
using TaskStatus = FableTodo.Domain.Tasks.TaskStatus;

namespace FableTodo.UnitTests.Domain;

public class TaskItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 7, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid WorkspaceId = Guid.NewGuid();
    private static readonly Guid CreatorId = Guid.NewGuid();

    private static TaskItem CreateTask(
        string title = "タイトル",
        string? description = null,
        DateTimeOffset? dueDate = null,
        RecurrenceType recurrence = RecurrenceType.None)
        => TaskItem.Create(WorkspaceId, CreatorId, title, description, dueDate, recurrence, Now);

    [Fact]
    public void Create_有効な入力_プロパティが設定される()
    {
        var dueDate = Now.AddDays(7);

        var task = TaskItem.Create(
            WorkspaceId, CreatorId, "設計を学ぶ", "モジュラーモノリスで作る", dueDate, RecurrenceType.None, Now);

        task.Id.Should().NotBeEmpty();
        task.WorkspaceId.Should().Be(WorkspaceId);
        task.CreatedByUserId.Should().Be(CreatorId);
        task.Title.Should().Be("設計を学ぶ");
        task.Description.Should().Be("モジュラーモノリスで作る");
        task.DueDate.Should().Be(dueDate);
        task.Status.Should().Be(TaskStatus.Todo);
        task.Recurrence.Should().Be(RecurrenceType.None);
        task.ReminderSentAt.Should().BeNull();
        task.CreatedAt.Should().Be(Now);
        task.UpdatedAt.Should().Be(Now);
    }

    [Fact]
    public void Create_タイトルが空白_例外が発生する()
    {
        var act = () => CreateTask(title: "   ");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_タイトルが上限超過_例外が発生する()
    {
        var act = () => CreateTask(title: new string('あ', TaskItem.TitleMaxLength + 1));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_タイトル前後の空白_トリムされる()
    {
        var task = CreateTask(title: "  タイトル  ");

        task.Title.Should().Be("タイトル");
    }

    [Fact]
    public void Create_期限にオフセット付き日時_UTCへ正規化される()
    {
        var jstDue = new DateTimeOffset(2026, 7, 10, 9, 0, 0, TimeSpan.FromHours(9));

        var task = CreateTask(dueDate: jstDue);

        task.DueDate!.Value.Offset.Should().Be(TimeSpan.Zero);
        task.DueDate.Value.Should().Be(jstDue);
    }

    [Fact]
    public void Create_繰り返しありで期限なし_例外が発生する()
    {
        var act = () => CreateTask(recurrence: RecurrenceType.Daily);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void UpdateDetails_有効な入力_値が更新される()
    {
        var task = CreateTask(title: "旧タイトル", description: "旧説明");
        var later = Now.AddHours(1);

        task.UpdateDetails("新タイトル", "新説明", later.AddDays(1), RecurrenceType.None, CreatorId, later);

        task.Title.Should().Be("新タイトル");
        task.Description.Should().Be("新説明");
        task.DueDate.Should().Be(later.AddDays(1));
        task.UpdatedAt.Should().Be(later);
        task.CreatedAt.Should().Be(Now);
    }

    [Fact]
    public void UpdateDetails_繰り返しありで期限なし_例外が発生する()
    {
        var task = CreateTask();

        var act = () => task.UpdateDetails("タイトル", null, null, RecurrenceType.Weekly, CreatorId, Now.AddHours(1));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void UpdateDetails_期限を変更_リマインド送信済みがリセットされる()
    {
        var task = CreateTask(dueDate: Now.AddDays(1));
        task.MarkReminderSent(Now);

        task.UpdateDetails("タイトル", null, Now.AddDays(2), RecurrenceType.None, CreatorId, Now.AddHours(1));

        task.ReminderSentAt.Should().BeNull();
    }

    [Fact]
    public void UpdateDetails_期限が同じ_リマインド送信済みが維持される()
    {
        var dueDate = Now.AddDays(1);
        var task = CreateTask(dueDate: dueDate);
        task.MarkReminderSent(Now);

        task.UpdateDetails("新タイトル", null, dueDate, RecurrenceType.None, CreatorId, Now.AddHours(1));

        task.ReminderSentAt.Should().Be(Now);
    }

    [Fact]
    public void TryChangeStatus_許可された遷移_状態と更新日時が変わりtrueを返す()
    {
        var task = CreateTask();
        var later = Now.AddHours(1);

        var result = task.TryChangeStatus(TaskStatus.InProgress, CreatorId, later);

        result.Should().BeTrue();
        task.Status.Should().Be(TaskStatus.InProgress);
        task.UpdatedAt.Should().Be(later);
    }

    [Fact]
    public void TryChangeStatus_許可されない遷移_状態が変わらずfalseを返す()
    {
        var task = CreateTask();

        var result = task.TryChangeStatus(TaskStatus.Done, CreatorId, Now.AddHours(1));

        result.Should().BeFalse();
        task.Status.Should().Be(TaskStatus.Todo);
        task.UpdatedAt.Should().Be(Now);
    }

    [Fact]
    public void TryChangeStatus_ワークフロー全体_TodoからDoneまで遷移できる()
    {
        var task = CreateTask();

        task.TryChangeStatus(TaskStatus.InProgress, CreatorId, Now.AddHours(1)).Should().BeTrue();
        task.TryChangeStatus(TaskStatus.InReview, CreatorId, Now.AddHours(2)).Should().BeTrue();
        task.TryChangeStatus(TaskStatus.Done, CreatorId, Now.AddHours(3)).Should().BeTrue();

        task.Status.Should().Be(TaskStatus.Done);
    }

    [Theory]
    [InlineData(RecurrenceType.Daily, 1)]
    [InlineData(RecurrenceType.Weekly, 7)]
    public void CreateNextOccurrence_日次週次_期限が日数分進んだタスクを返す(RecurrenceType recurrence, int expectedDays)
    {
        var dueDate = Now.AddDays(1);
        var task = CreateTask(title: "定例", description: "説明", dueDate: dueDate, recurrence: recurrence);
        var completedAt = Now.AddHours(5);

        var next = task.CreateNextOccurrence(completedAt);

        next.Should().NotBeNull();
        next.Id.Should().NotBe(task.Id);
        next.WorkspaceId.Should().Be(WorkspaceId);
        next.CreatedByUserId.Should().Be(CreatorId);
        next.Title.Should().Be("定例");
        next.Description.Should().Be("説明");
        next.DueDate.Should().Be(dueDate.AddDays(expectedDays));
        next.Status.Should().Be(TaskStatus.Todo);
        next.Recurrence.Should().Be(recurrence);
        next.CreatedAt.Should().Be(completedAt);
    }

    [Fact]
    public void CreateNextOccurrence_月次_期限が1ヶ月進んだタスクを返す()
    {
        var dueDate = new DateTimeOffset(2026, 7, 31, 0, 0, 0, TimeSpan.Zero);
        var task = CreateTask(dueDate: dueDate, recurrence: RecurrenceType.Monthly);

        var next = task.CreateNextOccurrence(Now);

        // 7/31 の1ヶ月後は 8/31
        next!.DueDate.Should().Be(new DateTimeOffset(2026, 8, 31, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void CreateNextOccurrence_繰り返しなし_nullを返す()
    {
        var task = CreateTask(dueDate: Now.AddDays(1));

        var next = task.CreateNextOccurrence(Now.AddHours(1));

        next.Should().BeNull();
    }

    [Fact]
    public void MarkReminderSent_呼び出し_送信日時が記録される()
    {
        var task = CreateTask(dueDate: Now.AddHours(3));
        var sentAt = Now.AddHours(1);

        task.MarkReminderSent(sentAt);

        task.ReminderSentAt.Should().Be(sentAt);
    }

    [Fact]
    public void Create_タスク作成_TaskCreatedEventが発行される()
    {
        var task = CreateTask(title: "イベント確認");

        var domainEvent = task.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TaskCreatedEvent>().Subject;
        domainEvent.TaskId.Should().Be(task.Id);
        domainEvent.WorkspaceId.Should().Be(WorkspaceId);
        domainEvent.ActorUserId.Should().Be(CreatorId);
        domainEvent.Title.Should().Be("イベント確認");
        domainEvent.OccurredAt.Should().Be(Now);
    }

    [Fact]
    public void TryChangeStatus_許可された遷移_TaskStatusChangedEventが発行される()
    {
        var task = CreateTask();
        task.ClearDomainEvents();
        var actorId = Guid.NewGuid();

        task.TryChangeStatus(TaskStatus.InProgress, actorId, Now.AddHours(1));

        var domainEvent = task.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TaskStatusChangedEvent>().Subject;
        domainEvent.OldStatus.Should().Be(TaskStatus.Todo);
        domainEvent.NewStatus.Should().Be(TaskStatus.InProgress);
        domainEvent.ActorUserId.Should().Be(actorId);
    }

    [Fact]
    public void TryChangeStatus_許可されない遷移_イベントは発行されない()
    {
        var task = CreateTask();
        task.ClearDomainEvents();

        task.TryChangeStatus(TaskStatus.Done, CreatorId, Now.AddHours(1));

        task.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void ClearDomainEvents_呼び出し_イベントが空になる()
    {
        var task = CreateTask();

        task.ClearDomainEvents();

        task.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void UpdateDetails_値を変更_新旧値を持つTaskUpdatedEventが発行される()
    {
        var task = CreateTask(title: "旧タイトル", description: "旧説明");
        task.ClearDomainEvents();

        task.UpdateDetails("新タイトル", "新説明", Now.AddDays(3), RecurrenceType.None, CreatorId, Now.AddHours(1));

        var domainEvent = task.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TaskUpdatedEvent>().Subject;
        domainEvent.OldTitle.Should().Be("旧タイトル");
        domainEvent.NewTitle.Should().Be("新タイトル");
        domainEvent.OldDescription.Should().Be("旧説明");
        domainEvent.NewDescription.Should().Be("新説明");
        domainEvent.OldDueDate.Should().BeNull();
        domainEvent.NewDueDate.Should().Be(Now.AddDays(3));
    }

    [Fact]
    public void UpdateDetails_変更なし_イベントは発行されない()
    {
        var task = CreateTask(title: "タイトル", description: "説明");
        task.ClearDomainEvents();

        task.UpdateDetails("タイトル", "説明", null, RecurrenceType.None, CreatorId, Now.AddHours(1));

        task.DomainEvents.Should().BeEmpty();
        task.UpdatedAt.Should().Be(Now);
    }

    [Fact]
    public void MarkDeleted_呼び出し_スナップショット付きのTaskDeletedEventが発行される()
    {
        var dueDate = Now.AddDays(2);
        var task = CreateTask(title: "削除対象", description: "説明", dueDate: dueDate, recurrence: RecurrenceType.Weekly);
        task.TryChangeStatus(TaskStatus.InProgress, CreatorId, Now);
        task.ClearDomainEvents();
        var actorId = Guid.NewGuid();

        task.MarkDeleted(actorId, Now.AddHours(1));

        var domainEvent = task.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TaskDeletedEvent>().Subject;
        domainEvent.Title.Should().Be("削除対象");
        domainEvent.Description.Should().Be("説明");
        domainEvent.DueDate.Should().Be(dueDate);
        domainEvent.Recurrence.Should().Be(RecurrenceType.Weekly);
        domainEvent.Status.Should().Be(TaskStatus.InProgress);
        domainEvent.CreatedByUserId.Should().Be(CreatorId);
        domainEvent.ActorUserId.Should().Be(actorId);
    }

    [Fact]
    public void RevertStatus_ワークフローで許可されない後退遷移_バイパスして巻き戻せる()
    {
        var task = CreateTask();
        task.TryChangeStatus(TaskStatus.InProgress, CreatorId, Now);
        task.TryChangeStatus(TaskStatus.InReview, CreatorId, Now);
        task.TryChangeStatus(TaskStatus.Done, CreatorId, Now);
        task.ClearDomainEvents();

        // Done → InReview は TaskWorkflow では許可されないが、Undo としては正当 (ADR 0006)
        task.RevertStatus(TaskStatus.InReview, CreatorId, Now.AddHours(1));

        task.Status.Should().Be(TaskStatus.InReview);
        var domainEvent = task.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TaskStatusChangedEvent>().Subject;
        domainEvent.OldStatus.Should().Be(TaskStatus.Done);
        domainEvent.NewStatus.Should().Be(TaskStatus.InReview);
    }

    [Fact]
    public void Restore_スナップショットから復元_同じIdと状態を持ちTaskCreatedEventを発行する()
    {
        var taskId = Guid.NewGuid();
        var createdAt = Now.AddDays(-3);
        var actorId = Guid.NewGuid();

        var restored = TaskItem.Restore(
            taskId, WorkspaceId, CreatorId,
            "復元タスク", "説明", Now.AddDays(1), RecurrenceType.Daily, TaskStatus.InReview, createdAt,
            actorId, Now);

        restored.Id.Should().Be(taskId);
        restored.Status.Should().Be(TaskStatus.InReview);
        restored.Recurrence.Should().Be(RecurrenceType.Daily);
        restored.CreatedAt.Should().Be(createdAt);
        restored.UpdatedAt.Should().Be(Now);
        var domainEvent = restored.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TaskCreatedEvent>().Subject;
        domainEvent.ActorUserId.Should().Be(actorId);
    }
}
