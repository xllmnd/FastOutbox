using FastOutbox.Abstractions.Queue;
using FastOutbox.Abstractions.Storage;
using FastOutbox.Core.Diagnostics;
using FastOutbox.Core.Dispatching;
using FastOutbox.Core.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace FastOutbox.Core.Workers;

public sealed class OutboxProcessorWorker : BackgroundService {
    private readonly IOutboxQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly FastOutboxOptions _options;
    private readonly ILogger<OutboxProcessorWorker> _logger;

    public OutboxProcessorWorker(
        IOutboxQueue queue,
        IServiceScopeFactory scopeFactory,
        IOptions<FastOutboxOptions> options,
        ILogger<OutboxProcessorWorker> logger) {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        await foreach (var message in _queue.DequeueAllAsync(stoppingToken)) {
            await ProcessMessageWithRetryAsync(message, stoppingToken);
        }
    }

    private async Task ProcessMessageWithRetryAsync(OutboxMessage message, CancellationToken cancellationToken) {
        while (!cancellationToken.IsCancellationRequested) {
            using var scope = _scopeFactory.CreateScope();
            var dispatcher = scope.ServiceProvider.GetRequiredService<IOutboxEventDispatcher>();
            var store = scope.ServiceProvider.GetRequiredService<IOutboxStore>();

            using var activity = FastOutboxDiagnostics.StartProcessActivity(
                message.EventType,
                message.Id,
                message.CorrelationId);

            try {
                await dispatcher.DispatchAsync(message, cancellationToken);
                await store.MarkAsProcessedAsync(message.Id, cancellationToken);
                return;
            } catch (Exception ex) {
                message.RetryCount++;
                var isDeadLetter = message.RetryCount >= _options.MaxRetryCount;

                activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                activity?.SetTag("messaging.message.retry_count", message.RetryCount);

                _logger.LogError(ex,
                "FastOutbox: Failed to process message. Id: {MessageId}, Attempt: {Retry}/{Max}, DeadLetter: {IsDeadLetter}",
                message.Id, message.RetryCount, _options.MaxRetryCount, isDeadLetter);

                await store.MarkAsFailedAsync(message.Id, ex.Message, isDeadLetter, cancellationToken);

                if (isDeadLetter)
                    return;

                await Task.Delay(_options.RetryDelay, cancellationToken);
            }
        }
    }
}
