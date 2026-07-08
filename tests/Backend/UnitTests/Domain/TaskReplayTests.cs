using Tasksmith.Domain.Tasks;
using FluentAssertions;
using TaskStatus = Tasksmith.Domain.Tasks.TaskStatus;

namespace Tasksmith.UnitTests.Domain;

public class TaskReplayTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 8, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid TaskId = Guid.NewGuid();
    private static readonly Guid WorkspaceId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public void Replay_イベントなし_nullを返す()
    {
        TaskReplay.Replay([]).Should().BeNull();
    }

    [Fact]
    public void Replay_作成のみ_初期状態を再構築する()
    {
        var state = TaskReplay.Replay([Created("最初のタスク")]);

        state.Should().Be(new TaskSnapshot(
            TaskId, "最初のタスク", null, null, RecurrenceType.None, TaskStatus.Todo, false));
    }

    [Fact]
    public void Replay_作成から完了までの一連のイベント_最終状態を再構築する()
    {
        var state = TaskReplay.Replay(
        [
            Created("タスク"),
            Updated("タスク", "改名後", newDueDate: Now.AddDays(1)),
            StatusChanged(TaskStatus.Todo, TaskStatus.InProgress),
            StatusChanged(TaskStatus.InProgress, TaskStatus.InReview),
            StatusChanged(TaskStatus.InReview, TaskStatus.Done),
        ]);

        state!.Title.Should().Be("改名後");
        state.DueDate.Should().Be(Now.AddDays(1));
        state.Status.Should().Be(TaskStatus.Done);
        state.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void Replay_削除イベント_削除済み状態になる()
    {
        var state = TaskReplay.Replay(
        [
            Created("タスク"),
            Deleted("タスク", TaskStatus.Todo),
        ]);

        state!.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Replay_削除後の復元_削除前の状態に戻る()
    {
        var state = TaskReplay.Replay(
        [
            Created("タスク"),
            StatusChanged(TaskStatus.Todo, TaskStatus.InProgress),
            Deleted("タスク", TaskStatus.InProgress),
            Created("タスク"), // 復元 (削除の Undo) は TaskCreatedEvent を再発行する
        ]);

        state!.IsDeleted.Should().BeFalse();
        state.Status.Should().Be(TaskStatus.InProgress);
    }

    [Fact]
    public void Replay_作成前の変更イベント_例外が発生する()
    {
        var act = () => TaskReplay.Replay([StatusChanged(TaskStatus.Todo, TaskStatus.InProgress)]);

        act.Should().Throw<InvalidOperationException>();
    }

    private static TaskCreatedEvent Created(string title)
        => new(TaskId, WorkspaceId, ActorId, title, Now);

    private static TaskUpdatedEvent Updated(
        string oldTitle, string newTitle, DateTimeOffset? newDueDate = null)
        => new(TaskId, WorkspaceId, ActorId,
            oldTitle, newTitle, null, null, null, newDueDate,
            RecurrenceType.None, RecurrenceType.None, Now);

    private static TaskStatusChangedEvent StatusChanged(TaskStatus oldStatus, TaskStatus newStatus)
        => new(TaskId, WorkspaceId, ActorId, "タスク", oldStatus, newStatus, Now);

    private static TaskDeletedEvent Deleted(string title, TaskStatus status)
        => new(TaskId, WorkspaceId, ActorId, title, null, null,
            RecurrenceType.None, status, ActorId, Now.AddDays(-1), Now);
}
