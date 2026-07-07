using FableTodo.Application.Common.Events;
using FableTodo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FableTodo.Infrastructure.Outbox;

/// <summary>
/// 未処理の Outbox メッセージをデシリアライズし、同期版と同じイベントハンドラを実行する。
/// 配信保証は at-least-once。失敗したメッセージは Error を記録して打ち切る。
/// </summary>
public sealed class OutboxProcessor(
    AppDbContext dbContext,
    DomainEventJsonSerializer serializer,
    DomainEventHandlerInvoker invoker,
    TimeProvider timeProvider,
    ILogger<OutboxProcessor> logger)
{
    private const int BatchSize = 20;

    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken)
    {
        var messages = await dbContext.OutboxMessages
            .Where(m => m.ProcessedAt == null)
            .OrderBy(m => m.OccurredAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        var processedCount = 0;
        foreach (var message in messages)
        {
            try
            {
                var domainEvent = serializer.Deserialize(message.EventType, message.Payload);
                await invoker.InvokeHandlersAsync(domainEvent, cancellationToken);
                message.MarkProcessed(timeProvider.GetUtcNow());
                processedCount++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.MarkFailed(ex.Message, timeProvider.GetUtcNow());
                logger.LogError(ex, "Outboxメッセージ {MessageId} ({EventType}) の処理に失敗しました",
                    message.Id, message.EventType);
            }

            // メッセージ単位で保存し、後続の失敗が処理済みマークを巻き込まないようにする
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return processedCount;
    }
}
