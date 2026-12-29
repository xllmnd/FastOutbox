using System.Diagnostics;
using FastOutbox.Abstractions.Events;
using FastOutbox.Abstractions.Queue;
using FastOutbox.Abstractions.Serialization;
using FastOutbox.Abstractions.Storage;
using LinqToDB.Data;

namespace FastOutbox.LinqToDB.Transactions;

public sealed class LinqToDbOutboxSession<TDataConnection> : ILinqToDbOutboxSession
    where TDataConnection : DataConnection {
    private readonly TDataConnection _connection;
    private readonly IOutboxStore _store;
    private readonly IOutboxQueue _queue;
    private readonly IOutboxSerializer _serializer;
    private readonly List<OutboxMessage> _pendingMessages = [];
    private DataConnectionTransaction? _transaction;

    public LinqToDbOutboxSession(
        TDataConnection connection,
        IOutboxStore store,
        IOutboxQueue queue,
        IOutboxSerializer serializer) {
        _connection = connection;
        _store = store;
        _queue = queue;
        _serializer = serializer;
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default) {
        _pendingMessages.Clear();
        _transaction = await _connection.BeginTransactionAsync(cancellationToken);
    }

    public async Task EnqueueEventAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IEvent {
        if (_transaction is null)
            throw new InvalidOperationException("BeginTransactionAsync() must be called before enqueuing events.");

        var eventType = @event.GetType();
        var assemblyQualifiedName = eventType.AssemblyQualifiedName
            ?? throw new InvalidOperationException($"Unable to resolve AssemblyQualifiedName for event type: {eventType.Name}");

        var message = new OutboxMessage {
            Id = @event.EventId,
            EventType = assemblyQualifiedName,
            Payload = _serializer.Serialize(@event),
            CorrelationId = Activity.Current?.Id,
            OccurredOnUtc = @event.OccurredOnUtc
        };

        await _store.AddAsync(message, cancellationToken);
        _pendingMessages.Add(message);
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default) {
        if (_transaction is null)
            throw new InvalidOperationException("No active transaction found to commit.");

        await _transaction.CommitAsync(cancellationToken);

        foreach (var message in _pendingMessages) {
            await _queue.EnqueueAsync(message, cancellationToken);
        }

        _pendingMessages.Clear();
        await DisposeTransactionAsync();
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default) {
        _pendingMessages.Clear();

        if (_transaction is not null) {
            await _transaction.RollbackAsync(cancellationToken);
            await DisposeTransactionAsync();
        }
    }

    private async Task DisposeTransactionAsync() {
        if (_transaction is not null) {
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async ValueTask DisposeAsync() {
        _pendingMessages.Clear();
        await DisposeTransactionAsync();
    }
}
