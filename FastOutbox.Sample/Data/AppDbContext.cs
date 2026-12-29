using FastOutbox.EntityFrameworkCore.Extensions;
using FastOutbox.Sample.Domain;
using Microsoft.EntityFrameworkCore;

namespace FastOutbox.Sample.Data;

public sealed class AppDbContext : DbContext {
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Order>(builder => {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.CustomerEmail).HasMaxLength(200).IsRequired();
        });

        // FastOutbox tablosunu ve indekslerini tek satırda ekliyoruz
        modelBuilder.ApplyFastOutboxConfiguration();
    }
}
