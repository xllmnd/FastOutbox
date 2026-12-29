using FastOutbox.Abstractions.Events;
using FastOutbox.Abstractions.Storage;
using FastOutbox.Core;
using FastOutbox.EntityFrameworkCore;
using FastOutbox.EntityFrameworkCore.Interceptors;
using FastOutbox.Tests.TestFixtures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FastOutbox.Tests.Integration;

public sealed class OutboxEndToEndTests : IAsyncLifetime {
    private readonly SqliteConnection _connection;

    public OutboxEndToEndTests() {
        // In-memory SQLite bağlantısı açık kaldığı sürece veritabanı korunur
        _connection = new SqliteConnection("DataSource=:memory:");
    }

    public async Task InitializeAsync() {
        TrackingEventHandler.Reset();
        await _connection.OpenAsync();
    }

    public async Task DisposeAsync() {
        await _connection.DisposeAsync();
    }

    private ServiceProvider BuildServiceProvider(int maxRetryCount = 2) {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddFastOutbox(options => {
            options.MaxRetryCount = maxRetryCount;
            options.RetryDelay = TimeSpan.FromMilliseconds(50);
        });

        services.AddScoped<IEventHandler<SampleTestEvent>, TrackingEventHandler>();
        services.AddFastOutboxEntityFrameworkCore<TestDbContext>();

        services.AddDbContext<TestDbContext>((sp, options) => {
            var interceptor = sp.GetRequiredService<OutboxSaveChangesInterceptor>();
            options.UseSqlite(_connection).AddInterceptors(interceptor);
        });

        var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        db.Database.EnsureCreated();

        return provider;
    }

    [Fact]
    public async Task FailingHandler_ShouldMoveToDeadLetter_AndRequeueShouldProcessIt() {
        // Arrange
        TrackingEventHandler.ShouldThrow = true;
        await using var provider = BuildServiceProvider(maxRetryCount: 2);

        var hostedServices = provider.GetServices<IHostedService>().ToList();
        foreach (var service in hostedServices)
            await service.StartAsync(CancellationToken.None);

        // Act 1: Hatalı işleyiciyle mesaj gönder
        using (var scope = provider.CreateScope()) {
            var db = scope.ServiceProvider.GetRequiredService<TestDbContext>();
            db.Entities.Add(SampleTestEntity.Create("Hatalı Sipariş"));
            await db.SaveChangesAsync();
        }

        // Retry'ların bitip DeadLetter'a düşmesini bekle
        await Task.Delay(400);

        using (var verifyScope = provider.CreateScope()) {
            var db = verifyScope.ServiceProvider.GetRequiredService<TestDbContext>();
            var msg = await db.Set<OutboxMessage>().SingleAsync();
            Assert.Equal(OutboxMessageStatus.DeadLetter, msg.Status);
            Assert.Equal(2, TrackingEventHandler.ExecutionCount);
        }

        // Act 2: Hatayı düzelt ve RequeueAsync(batchSize) çağır
        TrackingEventHandler.ShouldThrow = false;
        using (var requeueScope = provider.CreateScope()) {
            var manager = requeueScope.ServiceProvider.GetRequiredService<IOutboxDeadLetterManager>();
            var requeuedCount = await manager.RequeueAsync(batchSize: 10);
            Assert.Equal(1, requeuedCount);
        }

        await Task.Delay(300);

        // Assert: Mesaj başarıyla işlenmiş olmalı
        using (var finalScope = provider.CreateScope()) {
            var db = finalScope.ServiceProvider.GetRequiredService<TestDbContext>();
            var msg = await db.Set<OutboxMessage>().SingleAsync();
            Assert.Equal(OutboxMessageStatus.Processed, msg.Status);
            Assert.Single(TrackingEventHandler.ReceivedEvents);
        }

        foreach (var service in hostedServices)
            await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartupRecovery_ShouldRecoverUnprocessedMessagesFromDatabase() {
        // Arrange: Uygulama kapalıyken DB'ye doğrudan Pending mesaj bırak
        await using var provider = BuildServiceProvider();

        using (var setupScope = provider.CreateScope()) {
            var db = setupScope.ServiceProvider.GetRequiredService<TestDbContext>();
            db.Set<OutboxMessage>().Add(new OutboxMessage {
                EventType = typeof(SampleTestEvent).AssemblyQualifiedName!,
                Payload = """{"itemId":"01941234-5678-7000-8000-000000000001","name":"Yarım Kalan İş"}""",
                Status = OutboxMessageStatus.Pending
            });
            await db.SaveChangesAsync();
        }

        // Act: Servisleri ayağa kaldır (StartupRecoveryService tetiklenir)
        var hostedServices = provider.GetServices<IHostedService>().ToList();
        foreach (var service in hostedServices)
            await service.StartAsync(CancellationToken.None);

        await Task.Delay(300);

        // Assert: Açılışta yakalanıp işlenmiş olmalı
        Assert.Single(TrackingEventHandler.ReceivedEvents);
        Assert.Equal("Yarım Kalan İş", TrackingEventHandler.ReceivedEvents[0].Name);

        foreach (var service in hostedServices)
            await service.StopAsync(CancellationToken.None);
    }
}
