using FastOutbox.Abstractions.Events;
using FastOutbox.EntityFrameworkCore.Events;
using FastOutbox.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;

namespace FastOutbox.Tests.TestFixtures;

public sealed record SampleTestEvent(Guid ItemId, string Name) : IEvent;

public sealed class SampleTestEntity : IHasDomainEvents {
    private readonly List<IEvent> _domainEvents = [];
    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public string Title { get; private set; } = string.Empty;
    public IReadOnlyCollection<IEvent> DomainEvents => _domainEvents.AsReadOnly();

    public static SampleTestEntity Create(string title) {
        var entity = new SampleTestEntity { Title = title };
        entity._domainEvents.Add(new SampleTestEvent(entity.Id, title));
        return entity;
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}

public sealed class TestDbContext : DbContext {
    public TestDbContext(DbContextOptions<TestDbContext> options) : base(options) { }
    public DbSet<SampleTestEntity> Entities => Set<SampleTestEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        modelBuilder.Entity<SampleTestEntity>().HasKey(x => x.Id);
        modelBuilder.ApplyFastOutboxConfiguration();
    }
}

public sealed class TrackingEventHandler : IEventHandler<SampleTestEvent> {
    public static int ExecutionCount;
    public static bool ShouldThrow;
    public static readonly List<SampleTestEvent> ReceivedEvents = [];

    public static void Reset() {
        ExecutionCount = 0;
        ShouldThrow = false;
        ReceivedEvents.Clear();
    }

    public Task HandleAsync(SampleTestEvent @event, CancellationToken cancellationToken = default) {
        Interlocked.Increment(ref ExecutionCount);

        if (ShouldThrow)
            throw new InvalidOperationException("Test amaçlı simüle edilmiş hata.");

        ReceivedEvents.Add(@event);
        return Task.CompletedTask;
    }
}
