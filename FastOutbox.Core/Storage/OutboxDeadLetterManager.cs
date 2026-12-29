using FastOutbox.Abstractions.Queue;
using FastOutbox.Abstractions.Storage;
using Microsoft.Extensions.Logging;

namespace FastOutbox.Core.Storage;

public sealed class OutboxDeadLetterManager : IOutboxDeadLetterManager {
    private readonly IOutboxStore _store;
    private readonly IOutboxQueue _queue;
    private readonly ILogger<OutboxDeadLetterManager> _logger;

    public OutboxDeadLetterManager(
        IOutboxStore store,
        IOutboxQueue queue,
        ILogger<OutboxDeadLetterManager> logger) {
        _store = store;
        _queue = queue;
        _logger = logger;
    }

    public async Task<int> RequeueAsync(int batchSize = 100, CancellationToken cancellationToken = default) {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(batchSize, 0);

        var messages = await _store.RequeueDeadLettersAsync(batchSize, cancellationToken);

        foreach (var message in messages) {
            await _queue.EnqueueAsync(message, cancellationToken);
        }

        _logger.LogInformation("FastOutbox: Requeued {Count} dead-letter message(s).", messages.Count);
        return messages.Count;
    }
}
