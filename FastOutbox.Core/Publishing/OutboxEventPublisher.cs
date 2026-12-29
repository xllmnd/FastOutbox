using System.Diagnostics;
using FastOutbox.Abstractions.Events;
using FastOutbox.Abstractions.Queue;
using FastOutbox.Abstractions.Serialization;
using FastOutbox.Abstractions.Storage;
using FastOutbox.Core.Diagnostics;

namespace FastOutbox.Core.Publishing;

public sealed class OutboxEventPublisher : IEventPublisher {
    private readonly IOutboxStore _store;
    private readonly IOutboxQueue _queue;
    private readonly IOutboxSerializer _serializer;

    public OutboxEventPublisher(
        IOutboxStore store,
        IOutboxQueue queue,
        IOutboxSerializer serializer) {
        _store = store;
        _queue = queue;
        _serializer = serializer;
    }


    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IEvent {

        var eventType = @event.GetType();
        var assemblyQualifiedName = eventType.AssemblyQualifiedName
            ?? throw new InvalidOperationException($"Event type {eventType.Name} must have an AssemblyQualifiedName.");

        using var activity = FastOutboxDiagnostics.StartPublishActivity(eventType.Name, @event.EventId);

        var message = new OutboxMessage {
            Id = @event.EventId,
            EventType = assemblyQualifiedName,
            Payload = _serializer.Serialize(@event),
            CorrelationId = Activity.Current?.Id,
            OccurredOnUtc = @event.OccurredOnUtc
        };

        await _store.AddAsync(message, cancellationToken);
        await _queue.EnqueueAsync(message, cancellationToken);
    }
}
