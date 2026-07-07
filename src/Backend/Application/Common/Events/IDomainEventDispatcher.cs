using FableTodo.Domain.Common;

namespace FableTodo.Application.Common.Events;

/// <summary>
/// ドメインイベントの処理方法を抽象化する。実装差し替えで同期実行/Outbox を切り替える (ADR 0005)。
/// </summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken);
}
