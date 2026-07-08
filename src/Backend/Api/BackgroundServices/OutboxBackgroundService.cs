using Tasksmith.Infrastructure.Outbox;

namespace Tasksmith.Api.BackgroundServices;

/// <summary>
/// Outbox メッセージを定期的に処理するホストサービス (ADR 0005 コミット2)。
/// </summary>
public sealed class OutboxBackgroundService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<OutboxBackgroundService> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);

        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<OutboxProcessor>();
                var processedCount = await processor.ProcessPendingAsync(stoppingToken);

                if (processedCount > 0)
                {
                    logger.LogInformation("Outboxメッセージを {ProcessedCount} 件処理しました", processedCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox処理中にエラーが発生しました");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }
}
