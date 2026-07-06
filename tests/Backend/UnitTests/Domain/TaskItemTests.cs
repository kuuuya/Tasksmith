using FableTodo.Domain.Tasks;
using FluentAssertions;

namespace FableTodo.UnitTests.Domain;

public class TaskItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 6, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_有効な入力_プロパティが設定される()
    {
        var dueDate = Now.AddDays(7);

        var task = TaskItem.Create("設計を学ぶ", "モジュラーモノリスで作る", dueDate, Now);

        task.Id.Should().NotBeEmpty();
        task.Title.Should().Be("設計を学ぶ");
        task.Description.Should().Be("モジュラーモノリスで作る");
        task.DueDate.Should().Be(dueDate);
        task.IsCompleted.Should().BeFalse();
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
    public void Complete_未完了のタスク_完了になる()
    {
        var task = TaskItem.Create("タイトル", null, null, Now);
        var later = Now.AddHours(1);

        task.Complete(later);

        task.IsCompleted.Should().BeTrue();
        task.UpdatedAt.Should().Be(later);
    }

    [Fact]
    public void Complete_完了済みのタスク_更新日時が変わらない()
    {
        var task = TaskItem.Create("タイトル", null, null, Now);
        var first = Now.AddHours(1);
        task.Complete(first);

        task.Complete(Now.AddHours(2));

        task.IsCompleted.Should().BeTrue();
        task.UpdatedAt.Should().Be(first);
    }

    [Fact]
    public void Reopen_完了済みのタスク_未完了に戻る()
    {
        var task = TaskItem.Create("タイトル", null, null, Now);
        task.Complete(Now.AddHours(1));
        var later = Now.AddHours(2);

        task.Reopen(later);

        task.IsCompleted.Should().BeFalse();
        task.UpdatedAt.Should().Be(later);
    }

    [Fact]
    public void Reopen_未完了のタスク_更新日時が変わらない()
    {
        var task = TaskItem.Create("タイトル", null, null, Now);

        task.Reopen(Now.AddHours(1));

        task.IsCompleted.Should().BeFalse();
        task.UpdatedAt.Should().Be(Now);
    }
}
