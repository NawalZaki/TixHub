namespace TixHub.Domain.Common.Outbox;

/// <summary>
/// Durable record of a domain event that must be delivered at least once.
/// NFR-4: survives application restart — stored in the same DB transaction as the aggregate change.
/// NFR-5: processed exactly once via ProcessedAt guard.
/// </summary>
public sealed class OutboxMessage
{
    public Guid Id { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public string? Error { get; private set; }
    public int RetryCount { get; private set; }

    private OutboxMessage() { }

    public static OutboxMessage Create(string type, string payload) => new()
    {
        Id = Guid.NewGuid(),
        Type = type,
        Payload = payload,
        CreatedAt = DateTime.UtcNow
    };

    public void MarkProcessed() => ProcessedAt = DateTime.UtcNow;

    public void MarkFailed(string error)
    {
        Error = error;
        RetryCount++;
    }
}
