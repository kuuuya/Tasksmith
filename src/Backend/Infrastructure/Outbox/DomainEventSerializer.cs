using System.Text.Encodings.Web;
using System.Text.Json;
using FableTodo.Domain.Common;

namespace FableTodo.Infrastructure.Outbox;

/// <summary>
/// ドメインイベントと Outbox ペイロード (型名 + JSON) の相互変換。
/// 型名でシリアライズするため、イベント record のリネームには注意 (ADR 0005)。
/// </summary>
public sealed class DomainEventSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.General)
    {
        // Outbox テーブルを直接見たときに日本語が読めるようエスケープしない (DB 内部保存のみの用途)
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly Dictionary<string, Type> EventTypes = typeof(IDomainEvent).Assembly
        .GetTypes()
        .Where(t => typeof(IDomainEvent).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
        .ToDictionary(t => t.Name);

    public OutboxMessage ToOutboxMessage(IDomainEvent domainEvent)
        => OutboxMessage.Create(
            domainEvent.GetType().Name,
            JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), Options),
            domainEvent.OccurredAt);

    public IDomainEvent Deserialize(OutboxMessage message)
    {
        if (!EventTypes.TryGetValue(message.EventType, out var eventType))
        {
            throw new InvalidOperationException($"Unknown domain event type: {message.EventType}");
        }

        return (IDomainEvent)(JsonSerializer.Deserialize(message.Payload, eventType, Options)
            ?? throw new InvalidOperationException($"Failed to deserialize payload of '{message.EventType}'."));
    }
}
