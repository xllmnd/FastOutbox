using FastOutbox.Abstractions.Events;

namespace FastOutbox.EntityFrameworkCore.Events;

public interface IHasDomainEvents {
    IReadOnlyCollection<IEvent> DomainEvents { get; }
    void ClearDomainEvents();
}
