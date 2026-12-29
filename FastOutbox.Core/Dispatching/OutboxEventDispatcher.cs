using System.Collections.Concurrent;
using System.Reflection;
using FastOutbox.Abstractions.Events;
using FastOutbox.Abstractions.Serialization;
using FastOutbox.Abstractions.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace FastOutbox.Core.Dispatching;

public interface IOutboxEventDispatcher {
    Task DispatchAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}

public sealed class OutboxEventDispatcher : IOutboxEventDispatcher {
    private static readonly ConcurrentDictionary<Type, MethodInfo> HandleMethodCache = new();
    private readonly IServiceProvider _serviceProvider;
    private readonly IOutboxSerializer _serializer;

    public OutboxEventDispatcher(
        IServiceProvider serviceProvider,
        IOutboxSerializer serializer) {
        _serviceProvider = serviceProvider;
        _serializer = serializer;
    }

    public async Task DispatchAsync(OutboxMessage message, CancellationToken cancellationToken = default) {
        var eventType = Type.GetType(message.EventType)
            ?? throw new InvalidOperationException($"Unable to resolve event type: {message.EventType}");

        var @event = _serializer.Deserialize(message.Payload, eventType)
            ?? throw new InvalidOperationException($"Failed to deserialize message payload. MessageId: {message.Id}");

        var handlerInterfaceType = typeof(IEventHandler<>).MakeGenericType(eventType);
        var handlers = _serviceProvider.GetServices(handlerInterfaceType);

        var handleMethod = HandleMethodCache.GetOrAdd(handlerInterfaceType, static type =>
            type.GetMethod(nameof(IEventHandler<IEvent>.HandleAsync))!);

        foreach (var handler in handlers) {
            if (handler is null)
                continue;

            var task = (Task)handleMethod.Invoke(handler, [@event, cancellationToken])!;
            await task.ConfigureAwait(false);
        }
    }
}
