namespace FastOutbox.Abstractions.Storage;

public sealed class OutboxMessage {
    public Guid Id { get; init; } = Guid.CreateVersion7(); // Zaman sıralı GUID (Index dostu)
    public required string EventType { get; init; }
    public required string Payload { get; init; }
    public string? CorrelationId { get; init; } // Dağıtık izleme (Tracing) için
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
    public DateTime? ProcessedOnUtc { get; set; }
    public OutboxMessageStatus Status { get; set; } = OutboxMessageStatus.Pending;
    public int RetryCount { get; set; }
    public string? LastError { get; set; }
}
