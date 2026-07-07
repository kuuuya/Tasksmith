using System.Text.Encodings.Web;
using System.Text.Json;
using FableTodo.Domain.Common;

namespace FableTodo.Application.Common.Events;

/// <summary>
/// ドメインイベントと (型名 + JSON) の相互変換。Outbox と監査ストリームで共用する。
/// 型名でシリアライズするため、イベント record のリネームには注意 (ADR 0005 / 0006)。
/// </summary>
public sealed class DomainEventJsonSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.General)
    {
        // DB を直接見たときに日本語が読めるようエスケープしない (内部保存のみの用途)
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly Dictionary<string, Type> EventTypes = typeof(IDomainEvent).Assembly
        .GetTypes()
        .Where(t => typeof(IDomainEvent).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
        .ToDictionary(t => t.Name);

    public string GetEventTypeName(IDomainEvent domainEvent) => domainEvent.GetType().Name;

    public string Serialize(IDomainEvent domainEvent)
        => JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), Options);

    public IDomainEvent Deserialize(string eventTypeName, string payload)
    {
        if (!EventTypes.TryGetValue(eventTypeName, out var eventType))
        {
            throw new InvalidOperationException($"Unknown domain event type: {eventTypeName}");
        }

        return (IDomainEvent)(JsonSerializer.Deserialize(payload, eventType, Options)
            ?? throw new InvalidOperationException($"Failed to deserialize payload of '{eventTypeName}'."));
    }
}
