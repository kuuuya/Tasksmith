namespace Tasksmith.Infrastructure.Outbox;

/// <summary>
/// ドメインイベントの Outbox。業務データと同一トランザクションで書き込まれ、
/// OutboxProcessor が非同期に処理する (ADR 0005 コミット2)。
/// </summary>
public sealed class OutboxMessage
{
    public const int EventTypeMaxLength = 200;
    public const int ErrorMaxLength = 2000;

    public Guid Id { get; private set; }
    public string EventType { get; private set; } = null!;
    public string Payload { get; private set; } = null!;
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public string? Error { get; private set; }

    private OutboxMessage()
    {
        // EF Core 用
    }

    public static OutboxMessage Create(string eventType, string payload, DateTimeOffset occurredAt)
        => new()
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            Payload = payload,
            OccurredAt = occurredAt,
        };

    public void MarkProcessed(DateTimeOffset now)
    {
        ProcessedAt = now;
    }

    /// <summary>失敗を記録して打ち切る (デッドレター扱い。リトライは今後の課題)。</summary>
    public void MarkFailed(string error, DateTimeOffset now)
    {
        Error = error.Length <= ErrorMaxLength ? error : error[..ErrorMaxLength];
        ProcessedAt = now;
    }
}
