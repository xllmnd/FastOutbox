using FastOutbox.Abstractions.Events;

namespace FastOutbox.LinqToDB.Transactions;

public interface ILinqToDbOutboxSession : IAsyncDisposable {
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task EnqueueEventAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : IEvent;
    Task CommitAsync(CancellationToken cancellationToken = default);
    Task RollbackAsync(CancellationToken cancellationToken = default);
}
