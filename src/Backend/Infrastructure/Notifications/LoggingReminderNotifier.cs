using Tasksmith.Application.Abstractions;
using Tasksmith.Domain.Tasks;
using Microsoft.Extensions.Logging;

namespace Tasksmith.Infrastructure.Notifications;

/// <summary>
/// ログ出力のみのリマインダー通知。Stage 5 でメール/アプリ内通知に差し替える (ADR 0003)。
/// </summary>
public sealed class LoggingReminderNotifier(ILogger<LoggingReminderNotifier> logger) : IReminderNotifier
{
    public Task NotifyDueSoonAsync(TaskItem task, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "リマインダー: タスク「{Title}」の期限が近づいています (期限: {DueDate:yyyy-MM-dd HH:mm} UTC, Id: {TaskId})",
            task.Title,
            task.DueDate,
            task.Id);

        return Task.CompletedTask;
    }
}
