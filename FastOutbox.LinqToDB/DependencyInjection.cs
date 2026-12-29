using FastOutbox.Abstractions.Storage;
using FastOutbox.LinqToDB.Storage;
using FastOutbox.LinqToDB.Transactions;
using LinqToDB.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FastOutbox.LinqToDB;

public static class DependencyInjection {
    public static IServiceCollection AddFastOutboxLinqToDB<TDataConnection>(
        this IServiceCollection services)
        where TDataConnection : DataConnection {
        services.TryAddScoped<IOutboxStore, LinqToDbOutboxStore<TDataConnection>>();
        services.TryAddScoped<ILinqToDbOutboxSession, LinqToDbOutboxSession<TDataConnection>>();

        return services;
    }
}
