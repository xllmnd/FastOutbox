using FastOutbox.Abstractions.Storage;
using FastOutbox.Core;
using FastOutbox.EntityFrameworkCore;
using FastOutbox.EntityFrameworkCore.Interceptors;
using FastOutbox.Sample.Data;
using FastOutbox.Sample.Domain;
using Microsoft.EntityFrameworkCore;

namespace FastOutbox.Sample;

public class Program {
    public static async Task Main(string[] args) {
        var builder = WebApplication.CreateBuilder(args);

        // 1. FastOutbox Çekirdek ve Handler kaydı
        builder.Services.AddFastOutbox(options => {
            options.MaxRetryCount = 3;
            options.RetryDelay = TimeSpan.FromSeconds(2);
        }, typeof(Program).Assembly);

        // 2. FastOutbox EF Core kaydı
        builder.Services.AddFastOutboxEntityFrameworkCore<AppDbContext>();

        // 3. DbContext ve Interceptor bağlantısı
        builder.Services.AddDbContext<AppDbContext>((sp, options) => {
            var interceptor = sp.GetRequiredService<OutboxSaveChangesInterceptor>();
            options.UseSqlite("Data Source=fastoutbox_sample.db")
                   .AddInterceptors(interceptor);
        });

        var app = builder.Build();

        // Test için veritabanını otomatik oluştur
        using (var scope = app.Services.CreateScope()) {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();
        }

        // Sipariş oluşturma endpoint'i
        app.MapPost("/orders", async (CreateOrderRequest request, AppDbContext db, CancellationToken ct) => {
            var order = Order.Create(request.CustomerEmail, request.TotalAmount);

            db.Orders.Add(order);
            await db.SaveChangesAsync(ct);

            return Results.Ok(new { order.Id, Message = "Order created and event enqueued successfully." });
        });

        app.MapPost("/outbox/requeue-dead-letters", async (IOutboxDeadLetterManager deadLetterManager, int batchSize = 50, CancellationToken ct = default) => {
            var count = await deadLetterManager.RequeueAsync(batchSize, ct);
            return Results.Ok(new { RequeuedCount = count });
        });

        await app.RunAsync();
    }
}

public sealed record CreateOrderRequest(string CustomerEmail, decimal TotalAmount);
