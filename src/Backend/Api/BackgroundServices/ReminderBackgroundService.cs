using FableTodo.Application.Tasks;

namespace FableTodo.Api.BackgroundServices;

/// <summary>
/// 定期的にリマインド対象のタスクを走査するホストサービス。
/// 判定ロジックは Application の ReminderService に置く (ADR 0003)。
/// </summary>
public sealed class ReminderBackgroundService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<ReminderBackgroundService> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);

        do
        {
            try
            {
                // BackgroundService はシングルトンのため、Scoped なサービスはスコープを作って解決する
                using var scope = scopeFactory.CreateScope();
                var reminderService = scope.ServiceProvider.GetRequiredService<ReminderService>();
                var sentCount = await reminderService.SendDueRemindersAsync(stoppingToken);

                if (sentCount > 0)
                {
                    logger.LogInformation("リマインダーを {SentCount} 件送信しました", sentCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // 一時的な失敗 (DB未起動など) でサービス全体を落とさない
                logger.LogError(ex, "リマインダー送信中にエラーが発生しました");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }
}
