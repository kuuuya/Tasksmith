namespace Tasksmith.Domain.Tasks;

/// <summary>
/// タスク状態の遷移ルール。変更する場合はフロントエンドの
/// src/Frontend/src/features/tasks/task-utils.ts の allowedTransitions も更新すること。
/// </summary>
public static class TaskWorkflow
{
    private static readonly IReadOnlyDictionary<TaskStatus, TaskStatus[]> AllowedTransitions =
        new Dictionary<TaskStatus, TaskStatus[]>
        {
            [TaskStatus.Todo] = [TaskStatus.InProgress],
            [TaskStatus.InProgress] = [TaskStatus.InReview, TaskStatus.Todo],
            [TaskStatus.InReview] = [TaskStatus.Done, TaskStatus.InProgress],
            [TaskStatus.Done] = [TaskStatus.InProgress],
        };

    public static bool CanTransition(TaskStatus from, TaskStatus to)
        => AllowedTransitions.TryGetValue(from, out var nextStatuses) && nextStatuses.Contains(to);

    public static IReadOnlyList<TaskStatus> NextStatuses(TaskStatus from)
        => AllowedTransitions.TryGetValue(from, out var nextStatuses) ? nextStatuses : [];
}
