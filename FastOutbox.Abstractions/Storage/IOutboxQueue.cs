using FastOutbox.Abstractions.Storage;

namespace FastOutbox.Abstractions.Queue;

public interface IOutboxQueue {
    ValueTask EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    IAsyncEnumerable<OutboxMessage> DequeueAllAsync(CancellationToken cancellationToken = default);
}
