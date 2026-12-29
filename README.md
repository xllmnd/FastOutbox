# FastOutbox

FastOutbox is a lightweight, high-performance, and SOLID-compliant Outbox and In-Process Event Bus library for .NET.

Unlike traditional Outbox libraries that continuously poll the database, FastOutbox uses a Channel-First architecture powered by System.Threading.Channels. Database queries are only executed during application startup recovery to reload unprocessed messages. During normal runtime, committed events are pushed directly into an in-memory bounded channel for near-zero latency processing.

## Key Features

- Zero-Polling Runtime: Uses System.Threading.Channels (BoundedChannel) for backpressure-safe, lock-free in-memory event dispatching immediately after database commit.
- Startup Crash Recovery: Automatically scans and reloads Pending and Failed messages from the database on application startup before accepting incoming traffic.
- Multi-ORM Support: Modular storage providers for Entity Framework Core (via SaveChangesInterceptor) and LinqToDB (via transaction-safe session wrapper).
- Resilience and Dead-Letter Queue (DLQ): Configurable retry counts and delays. Poison messages are automatically moved to DeadLetter status and can be requeued in batches via IOutboxDeadLetterManager.
- Built-in OpenTelemetry Tracing: Zero-dependency distributed tracing support via System.Diagnostics.ActivitySource ("FastOutbox"), preserving W3C trace context across async boundaries.

## Packages

| Package | Description |
| :--- | :--- |
| FastOutbox.Abstractions | Zero-dependency core contracts (IEvent, IEventHandler, IOutboxStore). |
| FastOutbox.Core | Channel queue engine, startup recovery worker, retry processor, and diagnostics. |
| FastOutbox.EntityFrameworkCore | EF Core storage store, entity configuration, and SaveChangesInterceptor. |
| FastOutbox.LinqToDB | High-performance LinqToDB storage store, fluent mapping, and transaction session. |

## Quick Start (Entity Framework Core)

### 1. Install Packages

~~~bash
dotnet add package FastOutbox.Core
dotnet add package FastOutbox.EntityFrameworkCore
~~~

### 2. Define an Event and Handler

~~~csharp
using FastOutbox.Abstractions.Events;

public sealed record OrderCreatedEvent(
    Guid OrderId,
    string CustomerEmail,
    decimal TotalAmount) : IEvent;

public sealed class OrderCreatedEventHandler : IEventHandler<OrderCreatedEvent>
{
    public async Task HandleAsync(OrderCreatedEvent @event, CancellationToken cancellationToken = default)
    {
        // Send confirmation email or publish to external broker (RabbitMQ, Kafka, etc.)
        await Task.CompletedTask;
    }
}
~~~

### 3. Configure Your Domain Entity and DbContext

Implement IHasDomainEvents on your entity and apply the FastOutbox table configuration in your DbContext:

~~~csharp
using FastOutbox.Abstractions.Events;
using FastOutbox.EntityFrameworkCore.Events;
using FastOutbox.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;

public sealed class Order : IHasDomainEvents
{
    private readonly List<IEvent> _domainEvents = [];
    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public string CustomerEmail { get; private set; } = string.Empty;
    public decimal TotalAmount { get; private set; }

    public IReadOnlyCollection<IEvent> DomainEvents => _domainEvents.AsReadOnly();
    public void ClearDomainEvents() => _domainEvents.Clear();

    public static Order Create(string email, decimal amount)
    {
        var order = new Order { CustomerEmail = email, TotalAmount = amount };
        order._domainEvents.Add(new OrderCreatedEvent(order.Id, email, amount));
        return order;
    }
}

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyFastOutboxConfiguration();
    }
}
~~~

### 4. Register Services in Program.cs

~~~csharp
using FastOutbox.Core;
using FastOutbox.EntityFrameworkCore;
using FastOutbox.EntityFrameworkCore.Interceptors;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Register FastOutbox Core and scan assemblies for event handlers
builder.Services.AddFastOutbox(options =>
{
    options.ChannelCapacity = 10_000;
    options.RecoveryBatchSize = 500;
    options.MaxRetryCount = 3;
    options.RetryDelay = TimeSpan.FromSeconds(5);
}, typeof(Program).Assembly);

// 2. Register EF Core Store and Interceptor
builder.Services.AddFastOutboxEntityFrameworkCore<AppDbContext>();

// 3. Attach Interceptor to DbContext
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    var interceptor = sp.GetRequiredService<OutboxSaveChangesInterceptor>();
    options.UseSqlite("Data Source=app.db")
           .AddInterceptors(interceptor);
});
~~~

## Using with LinqToDB

For LinqToDB users, register AddFastOutboxLinqToDB and use ILinqToDbOutboxSession to ensure atomic commits:

~~~csharp
builder.Services.AddFastOutboxLinqToDB<AppDataConnection>();

// Inside your application service:
await session.BeginTransactionAsync(ct);
try
{
    await db.InsertAsync(order, token: ct);
    await session.EnqueueEventAsync(new OrderCreatedEvent(order.Id, order.CustomerEmail, order.TotalAmount), ct);
    await session.CommitAsync(ct);
}
catch
{
    await session.RollbackAsync(ct);
    throw;
}
~~~

## Dead-Letter Recovery

Messages that exceed MaxRetryCount are marked as DeadLetter. You can re-enqueue them in controlled batches once the underlying issue is resolved:

~~~csharp
public sealed class OutboxMaintenanceService(IOutboxDeadLetterManager deadLetterManager)
{
    public async Task<int> RetryFailedMessagesAsync(CancellationToken ct)
    {
        return await deadLetterManager.RequeueAsync(batchSize: 100, ct);
    }
}
~~~

## Observability (OpenTelemetry)

FastOutbox emits W3C-compliant traces using ActivitySource named "FastOutbox". Subscribe to it in your OpenTelemetry setup:

~~~csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddSource("FastOutbox"));
~~~

## License

This project is licensed under the MIT License.
