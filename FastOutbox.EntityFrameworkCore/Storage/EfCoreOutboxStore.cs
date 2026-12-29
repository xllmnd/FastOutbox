using FastOutbox.Abstractions.Storage;
using Microsoft.EntityFrameworkCore;

namespace FastOutbox.EntityFrameworkCore.Storage;

public sealed class EfCoreOutboxStore<TDbContext> : IOutboxStore
    where TDbContext : DbContext {
    private readonly TDbContext _dbContext;

    public EfCoreOutboxStore(TDbContext dbContext) {
        _dbContext = dbContext;
    }

    public async Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default) {
        await _dbContext.Set<OutboxMessage>().AddAsync(message, cancellationToken);
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingMessagesAsync(
        int batchSize,
        CancellationToken cancellationToken = default) {
        return await _dbContext.Set<OutboxMessage>()
            .AsNoTracking()
            .Where(x => x.Status == OutboxMessageStatus.Pending || x.Status == OutboxMessageStatus.Failed)
            .OrderBy(x => x.OccurredOnUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkAsProcessedAsync(Guid messageId, CancellationToken cancellationToken = default) {
        await _dbContext.Set<OutboxMessage>()
            .Where(x => x.Id == messageId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, OutboxMessageStatus.Processed)
                .SetProperty(x => x.ProcessedOnUtc, DateTime.UtcNow)
                .SetProperty(x => x.LastError, (string?)null),
                cancellationToken);
    }

    public async Task MarkAsFailedAsync(
        Guid messageId,
        string error,
        bool isDeadLetter,
        CancellationToken cancellationToken = default) {
        var newStatus = isDeadLetter ? OutboxMessageStatus.DeadLetter : OutboxMessageStatus.Failed;
        var truncatedError = error.Length > 2000 ? error[..2000] : error;

        await _dbContext.Set<OutboxMessage>()
            .Where(x => x.Id == messageId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, newStatus)
                .SetProperty(x => x.RetryCount, x => x.RetryCount + 1)
                .SetProperty(x => x.LastError, truncatedError),
                cancellationToken);
    }

    public async Task<IReadOnlyList<OutboxMessage>> RequeueDeadLettersAsync(
    int batchSize,
    CancellationToken cancellationToken = default) {
        var deadLetters = await _dbContext.Set<OutboxMessage>()
            .AsNoTracking()
            .Where(x => x.Status == OutboxMessageStatus.DeadLetter)
            .OrderBy(x => x.OccurredOnUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        if (deadLetters.Count == 0)
            return deadLetters;

        var ids = deadLetters.Select(x => x.Id).ToList();

        await _dbContext.Set<OutboxMessage>()
            .Where(x => ids.Contains(x.Id))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, OutboxMessageStatus.Pending)
                .SetProperty(x => x.RetryCount, 0)
                .SetProperty(x => x.LastError, (string?)null),
                cancellationToken);

        foreach (var msg in deadLetters) {
            msg.Status = OutboxMessageStatus.Pending;
            msg.RetryCount = 0;
            msg.LastError = null;
        }

        return deadLetters;
    }

}
