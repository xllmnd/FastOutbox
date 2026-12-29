using FastOutbox.Abstractions.Storage;

namespace FastOutbox.Abstractions.Storage;

public interface IOutboxStore {
    Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OutboxMessage>> GetPendingMessagesAsync(int batchSize, CancellationToken cancellationToken = default);
    Task MarkAsProcessedAsync(Guid messageId, CancellationToken cancellationToken = default);
    Task MarkAsFailedAsync(Guid messageId, string error, bool isDeadLetter, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OutboxMessage>> RequeueDeadLettersAsync(int batchSize, CancellationToken cancellationToken = default);
}
