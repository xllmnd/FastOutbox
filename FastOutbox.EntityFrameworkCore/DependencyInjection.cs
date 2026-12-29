using FastOutbox.Abstractions.Storage;
using FastOutbox.EntityFrameworkCore.Interceptors;
using FastOutbox.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FastOutbox.EntityFrameworkCore;

public static class DependencyInjection {
    public static IServiceCollection AddFastOutboxEntityFrameworkCore<TDbContext>(
        this IServiceCollection services)
        where TDbContext : DbContext {
        services.TryAddScoped<IOutboxStore, EfCoreOutboxStore<TDbContext>>();
        services.TryAddScoped<OutboxSaveChangesInterceptor>();

        return services;
    }
}
