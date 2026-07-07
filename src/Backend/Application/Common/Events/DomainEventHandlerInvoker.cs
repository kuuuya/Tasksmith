using FableTodo.Domain.Common;
using Microsoft.Extensions.DependencyInjection;

namespace FableTodo.Application.Common.Events;

/// <summary>
/// イベントの実行時型に対応する IDomainEventHandler をすべて解決して実行する。
/// 同期ディスパッチャと Outbox プロセッサの両方から使う。
/// </summary>
public sealed class DomainEventHandlerInvoker(IServiceProvider serviceProvider)
{
    public async Task InvokeHandlersAsync(IDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
        var handleMethod = handlerType.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.HandleAsync))!;

        foreach (var handler in serviceProvider.GetServices(handlerType))
        {
            await (Task)handleMethod.Invoke(handler, [domainEvent, cancellationToken])!;
        }
    }
}
