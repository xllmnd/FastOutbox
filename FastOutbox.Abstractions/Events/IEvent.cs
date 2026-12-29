namespace FastOutbox.Abstractions.Events;

public interface IEvent {
    Guid EventId => Guid.CreateVersion7();
    DateTime OccurredOnUtc => DateTime.UtcNow;
}
