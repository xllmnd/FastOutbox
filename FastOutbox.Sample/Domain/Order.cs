using FastOutbox.Abstractions.Events;
using FastOutbox.EntityFrameworkCore.Events;
using FastOutbox.Sample.Events;

namespace FastOutbox.Sample.Domain;

public sealed class Order : IHasDomainEvents {
    private readonly List<IEvent> _domainEvents = [];

    public Guid Id { get; private set; }
    public string CustomerEmail { get; private set; } = string.Empty;
    public decimal TotalAmount { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<IEvent> DomainEvents => _domainEvents.AsReadOnly();

    private Order() { }

    public static Order Create(string customerEmail, decimal totalAmount) {
        var order = new Order {
            Id = Guid.CreateVersion7(),
            CustomerEmail = customerEmail,
            TotalAmount = totalAmount,
            CreatedAtUtc = DateTime.UtcNow
        };

        // Sipariş oluştuğu an Domain Event'i içine ekliyoruz
        order._domainEvents.Add(new OrderCreatedEvent(order.Id, order.CustomerEmail, order.TotalAmount));

        return order;
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
