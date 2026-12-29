using FastOutbox.Abstractions.Queue;
using FastOutbox.Abstractions.Storage;
using FastOutbox.Core.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FastOutbox.Core.Workers;

public sealed class StartupRecoveryService : IHostedService {
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOutboxQueue _queue;
    private readonly FastOutboxOptions _options;
    private readonly ILogger<StartupRecoveryService> _logger;

    public StartupRecoveryService(
        IServiceScopeFactory scopeFactory,
        IOutboxQueue queue,
        IOptions<FastOutboxOptions> options,
        ILogger<StartupRecoveryService> logger) {
        _scopeFactory = scopeFactory;
        _queue = queue;
        _options = options.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken) {
        _logger.LogInformation("FastOutbox: Starting startup recovery scan...");

        using var scope = _scopeFactory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IOutboxStore>();

        int totalRecovered = 0;
        IReadOnlyList<OutboxMessage> batch;

        do {
            batch = await store.GetPendingMessagesAsync(_options.RecoveryBatchSize, cancellationToken);
            foreach (var message in batch) {
                await _queue.EnqueueAsync(message, cancellationToken);
                totalRecovered++;
            }
        }
        while (batch.Count == _options.RecoveryBatchSize && !cancellationToken.IsCancellationRequested);

        _logger.LogInformation("FastOutbox: {Count} unprocessed message(s) enqueued. Service is ready.", totalRecovered);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
