using FastOutbox.Abstractions.Events;
using FastOutbox.Sample.Events;

namespace FastOutbox.Sample.EventHandlers;

public sealed class OrderCreatedEventHandler : IEventHandler<OrderCreatedEvent> {
    private readonly ILogger<OrderCreatedEventHandler> _logger;

    public OrderCreatedEventHandler(ILogger<OrderCreatedEventHandler> logger) {
        _logger = logger;
    }

    public async Task HandleAsync(OrderCreatedEvent @event, CancellationToken cancellationToken = default) {
        _logger.LogInformation(
            "[EVENT PROCESSED] Order Id: {OrderId} | Customer: {Email} | Amount: {Amount:C}",
            @event.OrderId,
            @event.CustomerEmail,
            @event.TotalAmount);

        //throw new Exception("Simüle edilmiş hata!");

        // For example, this is where an email is sent or a message is published to RabbitMQ/Kafka.
        await Task.Delay(TimeSpan.FromSeconds(15), cancellationToken);
    }
}
