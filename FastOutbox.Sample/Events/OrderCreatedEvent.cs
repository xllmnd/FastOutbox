using FastOutbox.Abstractions.Events;

namespace FastOutbox.Sample.Events;

public sealed record OrderCreatedEvent(
    Guid OrderId,
    string CustomerEmail,
    decimal TotalAmount) : IEvent;
