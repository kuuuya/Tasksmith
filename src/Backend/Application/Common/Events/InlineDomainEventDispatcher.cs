using Tasksmith.Domain.Common;

namespace Tasksmith.Application.Common.Events;

/// <summary>
/// ハンドラを即時実行する同期ディスパッチャ。呼び出し元の SaveChanges と
/// 同一トランザクションでハンドラの書き込みが永続化される (ADR 0005 コミット1)。
/// </summary>
public sealed class InlineDomainEventDispatcher(DomainEventHandlerInvoker invoker) : IDomainEventDispatcher
{
    public async Task DispatchAsync(
        IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
        {
            await invoker.InvokeHandlersAsync(domainEvent, cancellationToken);
        }
    }
}
