using Tasksmith.Domain.Tasks;

namespace Tasksmith.Application.Abstractions;

/// <summary>
/// 期限が近いタスクの通知ポート。現段階の実装はログ出力のみ (Stage 5 で本物の通知に差し替える)。
/// </summary>
public interface IReminderNotifier
{
    Task NotifyDueSoonAsync(TaskItem task, CancellationToken cancellationToken);
}
