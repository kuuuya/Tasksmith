using FableTodo.Domain.Tasks;
using FluentAssertions;
using TaskStatus = FableTodo.Domain.Tasks.TaskStatus;

namespace FableTodo.UnitTests.Domain;

public class TaskWorkflowTests
{
    [Theory]
    [InlineData(TaskStatus.Todo, TaskStatus.InProgress)]
    [InlineData(TaskStatus.InProgress, TaskStatus.InReview)]
    [InlineData(TaskStatus.InProgress, TaskStatus.Todo)]
    [InlineData(TaskStatus.InReview, TaskStatus.Done)]
    [InlineData(TaskStatus.InReview, TaskStatus.InProgress)]
    [InlineData(TaskStatus.Done, TaskStatus.InProgress)]
    public void CanTransition_許可された遷移_trueを返す(TaskStatus from, TaskStatus to)
    {
        TaskWorkflow.CanTransition(from, to).Should().BeTrue();
    }

    [Theory]
    [InlineData(TaskStatus.Todo, TaskStatus.InReview)]
    [InlineData(TaskStatus.Todo, TaskStatus.Done)]
    [InlineData(TaskStatus.Todo, TaskStatus.Todo)]
    [InlineData(TaskStatus.InProgress, TaskStatus.Done)]
    [InlineData(TaskStatus.InReview, TaskStatus.Todo)]
    [InlineData(TaskStatus.Done, TaskStatus.Todo)]
    [InlineData(TaskStatus.Done, TaskStatus.InReview)]
    [InlineData(TaskStatus.Done, TaskStatus.Done)]
    public void CanTransition_許可されない遷移_falseを返す(TaskStatus from, TaskStatus to)
    {
        TaskWorkflow.CanTransition(from, to).Should().BeFalse();
    }

    [Fact]
    public void NextStatuses_全ての状態_遷移先が定義されている()
    {
        foreach (var status in Enum.GetValues<TaskStatus>())
        {
            TaskWorkflow.NextStatuses(status).Should().NotBeEmpty(
                $"状態 {status} に遷移先が定義されていないとタスクが行き止まりになる");
        }
    }
}
