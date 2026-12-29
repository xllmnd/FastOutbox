using FastOutbox.Abstractions.Events;
using FastOutbox.Abstractions.Queue;
using FastOutbox.Abstractions.Serialization;
using FastOutbox.Abstractions.Storage;
using FastOutbox.Core.Dispatching;
using FastOutbox.Core.Options;
using FastOutbox.Core.Publishing;
using FastOutbox.Core.Queue;
using FastOutbox.Core.Serialization;
using FastOutbox.Core.Storage;
using FastOutbox.Core.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Reflection;

namespace FastOutbox.Core;

public static class DependencyInjection {
    public static IServiceCollection AddFastOutbox(
        this IServiceCollection services,
        Action<FastOutboxOptions>? configureOptions = null,
        params Assembly[] handlerAssemblies) {
        if (configureOptions is not null)
            services.Configure(configureOptions);
        else
            services.Configure<FastOutboxOptions>(_ => { });

        services.TryAddSingleton<IOutboxQueue, ChannelOutboxQueue>();
        services.TryAddSingleton<IOutboxSerializer, SystemTextJsonOutboxSerializer>();
        services.TryAddScoped<IEventPublisher, OutboxEventPublisher>();
        services.TryAddScoped<IOutboxEventDispatcher, OutboxEventDispatcher>();
        services.TryAddScoped<IOutboxDeadLetterManager, OutboxDeadLetterManager>();


        RegisterEventHandlers(services, handlerAssemblies);

        // Start the consumer worker first, then recover pending messages from the database
        services.AddHostedService<StartupRecoveryService>();
        services.AddHostedService<OutboxProcessorWorker>();

        return services;
    }

    private static void RegisterEventHandlers(IServiceCollection services, Assembly[] assemblies) {
        if (assemblies.Length == 0)
            return;

        var handlerInterfaceType = typeof(IEventHandler<>);

        var handlerTypes = assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterfaceType)
                .Select(i => new { Interface = i, Implementation = t }));

        foreach (var item in handlerTypes) {
            services.TryAddEnumerable(ServiceDescriptor.Scoped(item.Interface, item.Implementation));
        }
    }
}
