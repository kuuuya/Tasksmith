using Tasksmith.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using TaskStatus = Tasksmith.Domain.Tasks.TaskStatus;

namespace Tasksmith.Application.Tasks;

public sealed class ReminderService(
    IAppDbContext dbContext,
    IReminderNotifier notifier,
    TimeProvider timeProvider)
{
    /// <summary>この時間以内に期限が来る (または期限超過の) タスクをリマインド対象とする。</summary>
    public static readonly TimeSpan DueSoonWindow = TimeSpan.FromHours(24);

    /// <summary>
    /// リマインド対象のタスクに通知を送り、送信済みとして記録する。送信件数を返す。
    /// </summary>
    public async Task<int> SendDueRemindersAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var threshold = now + DueSoonWindow;

        var dueTasks = await dbContext.Tasks
            .Where(t => t.DueDate != null
                && t.DueDate <= threshold
                && t.Status != TaskStatus.Done
                && t.ReminderSentAt == null)
            .ToListAsync(cancellationToken);

        foreach (var task in dueTasks)
        {
            await notifier.NotifyDueSoonAsync(task, cancellationToken);
            task.MarkReminderSent(now);
        }

        if (dueTasks.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return dueTasks.Count;
    }
}
