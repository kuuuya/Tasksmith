using Tasksmith.Application.Common.Events;
using Tasksmith.Domain.Common;
using Tasksmith.Infrastructure.Persistence;

namespace Tasksmith.Infrastructure.Outbox;

/// <summary>
/// イベントを即時実行せず OutboxMessages へ書き込むディスパッチャ。
/// 呼び出し元の SaveChanges と同一トランザクションで保存され、
/// 処理は OutboxProcessor が非同期に行う (ADR 0005 コミット2)。
/// </summary>
public sealed class OutboxDomainEventDispatcher(
    AppDbContext dbContext,
    DomainEventJsonSerializer serializer) : IDomainEventDispatcher
{
    public Task DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
        {
            dbContext.OutboxMessages.Add(OutboxMessage.Create(
                serializer.GetEventTypeName(domainEvent),
                serializer.Serialize(domainEvent),
                domainEvent.OccurredAt));
        }

        return Task.CompletedTask;
    }
}
