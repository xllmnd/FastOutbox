using FastOutbox.Abstractions.Storage;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.Async;

namespace FastOutbox.LinqToDB.Storage;

public sealed class LinqToDbOutboxStore<TDataConnection> : IOutboxStore
    where TDataConnection : DataConnection {
    private readonly TDataConnection _connection;

    public LinqToDbOutboxStore(TDataConnection connection) {
        _connection = connection;
    }

    public async Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default) {
        await _connection.InsertAsync(message, token: cancellationToken);
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingMessagesAsync(
        int batchSize,
        CancellationToken cancellationToken = default) {
        return await _connection.GetTable<OutboxMessage>()
            .Where(x => x.Status == OutboxMessageStatus.Pending || x.Status == OutboxMessageStatus.Failed)
            .OrderBy(x => x.OccurredOnUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkAsProcessedAsync(Guid messageId, CancellationToken cancellationToken = default) {
        await _connection.GetTable<OutboxMessage>()
            .Where(x => x.Id == messageId)
            .Set(x => x.Status, OutboxMessageStatus.Processed)
            .Set(x => x.ProcessedOnUtc, DateTime.UtcNow)
            .Set(x => x.LastError, (string?)null)
            .UpdateAsync(cancellationToken);
    }

    public async Task MarkAsFailedAsync(
        Guid messageId,
        string error,
        bool isDeadLetter,
        CancellationToken cancellationToken = default) {
        var newStatus = isDeadLetter ? OutboxMessageStatus.DeadLetter : OutboxMessageStatus.Failed;
        var truncatedError = error.Length > 2000 ? error[..2000] : error;

        await _connection.GetTable<OutboxMessage>()
            .Where(x => x.Id == messageId)
            .Set(x => x.Status, newStatus)
            .Set(x => x.RetryCount, x => x.RetryCount + 1)
            .Set(x => x.LastError, truncatedError)
            .UpdateAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OutboxMessage>> RequeueDeadLettersAsync(
    int batchSize,
    CancellationToken cancellationToken = default) {
        var deadLetters = await _connection.GetTable<OutboxMessage>()
            .Where(x => x.Status == OutboxMessageStatus.DeadLetter)
            .OrderBy(x => x.OccurredOnUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        if (deadLetters.Count == 0)
            return deadLetters;

        var ids = deadLetters.Select(x => x.Id).ToList();

        await _connection.GetTable<OutboxMessage>()
            .Where(x => ids.Contains(x.Id))
            .Set(x => x.Status, OutboxMessageStatus.Pending)
            .Set(x => x.RetryCount, 0)
            .Set(x => x.LastError, (string?)null)
            .UpdateAsync(cancellationToken);

        foreach (var msg in deadLetters) {
            msg.Status = OutboxMessageStatus.Pending;
            msg.RetryCount = 0;
            msg.LastError = null;
        }

        return deadLetters;
    }

}
