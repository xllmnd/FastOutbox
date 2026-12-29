using System.Diagnostics;
using FastOutbox.Abstractions.Queue;
using FastOutbox.Abstractions.Serialization;
using FastOutbox.Abstractions.Storage;
using FastOutbox.EntityFrameworkCore.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FastOutbox.EntityFrameworkCore.Interceptors;

public sealed class OutboxSaveChangesInterceptor : SaveChangesInterceptor {
    private readonly IOutboxQueue _queue;
    private readonly IOutboxSerializer _serializer;
    private readonly List<OutboxMessage> _pendingQueueMessages = [];

    public OutboxSaveChangesInterceptor(
        IOutboxQueue queue,
        IOutboxSerializer serializer) {
        _queue = queue;
        _serializer = serializer;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default) {
        if (eventData.Context is not null) {
            CaptureDomainEvents(eventData.Context);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default) {
        var baseResult = await base.SavedChangesAsync(eventData, result, cancellationToken);

        foreach (var message in _pendingQueueMessages) {
            await _queue.EnqueueAsync(message, cancellationToken);
        }

        _pendingQueueMessages.Clear();
        return baseResult;
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default) {
        _pendingQueueMessages.Clear();
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void CaptureDomainEvents(DbContext context) {
        _pendingQueueMessages.Clear();

        var entitiesWithEvents = context.ChangeTracker
            .Entries<IHasDomainEvents>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .Select(e => e.Entity)
            .ToList();

        if (entitiesWithEvents.Count == 0)
            return;

        foreach (var entity in entitiesWithEvents) {
            foreach (var domainEvent in entity.DomainEvents) {
                var eventType = domainEvent.GetType();
                var assemblyQualifiedName = eventType.AssemblyQualifiedName
                    ?? throw new InvalidOperationException($"Unable to resolve AssemblyQualifiedName for event type: {eventType.Name}");


                var outboxMessage = new OutboxMessage {
                    Id = domainEvent.EventId,
                    EventType = assemblyQualifiedName,
                    Payload = _serializer.Serialize(domainEvent),
                    CorrelationId = Activity.Current?.Id,
                    OccurredOnUtc = domainEvent.OccurredOnUtc
                };

                context.Set<OutboxMessage>().Add(outboxMessage);
                _pendingQueueMessages.Add(outboxMessage);
            }

            entity.ClearDomainEvents();
        }
    }
}
