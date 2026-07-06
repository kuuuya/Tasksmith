using FableTodo.Domain.Tasks;
using FluentAssertions;
using TaskStatus = FableTodo.Domain.Tasks.TaskStatus;

namespace FableTodo.UnitTests.Domain;

public class TaskItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 7, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_有効な入力_プロパティが設定される()
    {
        var dueDate = Now.AddDays(7);

        var task = TaskItem.Create("設計を学ぶ", "モジュラーモノリスで作る", dueDate, Now);

        task.Id.Should().NotBeEmpty();
        task.Title.Should().Be("設計を学ぶ");
        task.Description.Should().Be("モジュラーモノリスで作る");
        task.DueDate.Should().Be(dueDate);
        task.Status.Should().Be(TaskStatus.Todo);
        task.CreatedAt.Should().Be(Now);
        task.UpdatedAt.Should().Be(Now);
    }

    [Fact]
    public void Create_タイトルが空白_例外が発生する()
    {
        var act = () => TaskItem.Create("   ", null, null, Now);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_タイトルが上限超過_例外が発生する()
    {
        var act = () => TaskItem.Create(new string('あ', TaskItem.TitleMaxLength + 1), null, null, Now);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_タイトル前後の空白_トリムされる()
    {
        var task = TaskItem.Create("  タイトル  ", null, null, Now);

        task.Title.Should().Be("タイトル");
    }

    [Fact]
    public void Create_期限にオフセット付き日時_UTCへ正規化される()
    {
        var jstDue = new DateTimeOffset(2026, 7, 10, 9, 0, 0, TimeSpan.FromHours(9));

        var task = TaskItem.Create("タイトル", null, jstDue, Now);

        task.DueDate!.Value.Offset.Should().Be(TimeSpan.Zero);
        task.DueDate.Value.Should().Be(jstDue);
    }

    [Fact]
    public void UpdateDetails_有効な入力_値が更新される()
    {
        var task = TaskItem.Create("旧タイトル", "旧説明", null, Now);
        var later = Now.AddHours(1);

        task.UpdateDetails("新タイトル", "新説明", later.AddDays(1), later);

        task.Title.Should().Be("新タイトル");
        task.Description.Should().Be("新説明");
        task.DueDate.Should().Be(later.AddDays(1));
        task.UpdatedAt.Should().Be(later);
        task.CreatedAt.Should().Be(Now);
    }

    [Fact]
    public void TryChangeStatus_許可された遷移_状態と更新日時が変わりtrueを返す()
    {
        var task = TaskItem.Create("タイトル", null, null, Now);
        var later = Now.AddHours(1);

        var result = task.TryChangeStatus(TaskStatus.InProgress, later);

        result.Should().BeTrue();
        task.Status.Should().Be(TaskStatus.InProgress);
        task.UpdatedAt.Should().Be(later);
    }

    [Fact]
    public void TryChangeStatus_許可されない遷移_状態が変わらずfalseを返す()
    {
        var task = TaskItem.Create("タイトル", null, null, Now);

        var result = task.TryChangeStatus(TaskStatus.Done, Now.AddHours(1));

        result.Should().BeFalse();
        task.Status.Should().Be(TaskStatus.Todo);
        task.UpdatedAt.Should().Be(Now);
    }

    [Fact]
    public void TryChangeStatus_同じ状態への遷移_falseを返す()
    {
        var task = TaskItem.Create("タイトル", null, null, Now);

        var result = task.TryChangeStatus(TaskStatus.Todo, Now.AddHours(1));

        result.Should().BeFalse();
        task.UpdatedAt.Should().Be(Now);
    }

    [Fact]
    public void TryChangeStatus_ワークフロー全体_TodoからDoneまで遷移できる()
    {
        var task = TaskItem.Create("タイトル", null, null, Now);

        task.TryChangeStatus(TaskStatus.InProgress, Now.AddHours(1)).Should().BeTrue();
        task.TryChangeStatus(TaskStatus.InReview, Now.AddHours(2)).Should().BeTrue();
        task.TryChangeStatus(TaskStatus.Done, Now.AddHours(3)).Should().BeTrue();

        task.Status.Should().Be(TaskStatus.Done);
    }
}
