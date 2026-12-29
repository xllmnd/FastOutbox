using FastOutbox.Abstractions.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FastOutbox.EntityFrameworkCore.Configurations;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage> {
    private readonly string _tableName;
    private readonly string? _schema;

    public OutboxMessageConfiguration(string tableName = "OutboxMessages", string? schema = null) {
        _tableName = tableName;
        _schema = schema;
    }

    public void Configure(EntityTypeBuilder<OutboxMessage> builder) {
        builder.ToTable(_tableName, _schema);

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.EventType).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Payload).IsRequired();
        builder.Property(x => x.CorrelationId).HasMaxLength(128);
        builder.Property(x => x.OccurredOnUtc).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.RetryCount).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(2000);

        // Composite index for fast startup recovery queries filtering by Status and OccurredOnUtc
        builder.HasIndex(x => new { x.Status, x.OccurredOnUtc })
            .HasDatabaseName("IX_OutboxMessages_Status_OccurredOnUtc");
    }
}
