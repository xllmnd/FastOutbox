using FastOutbox.Abstractions.Storage;
using LinqToDB.Mapping;

namespace FastOutbox.LinqToDB.Mapping;

public static class OutboxMappingSchema {
    public static MappingSchema Create(string tableName = "OutboxMessages", string? schemaName = null) {
        var schema = new MappingSchema();
        var builder = new FluentMappingBuilder(schema);

        var entityBuilder = builder.Entity<OutboxMessage>()
            .HasTableName(tableName);

        if (!string.IsNullOrWhiteSpace(schemaName)) {
            entityBuilder.HasSchemaName(schemaName);
        }

        entityBuilder
            .Property(x => x.Id).IsPrimaryKey().IsNotNull()
            .Property(x => x.EventType).HasLength(500).IsNotNull()
            .Property(x => x.Payload).IsNotNull()
            .Property(x => x.CorrelationId).HasLength(128)
            .Property(x => x.OccurredOnUtc).IsNotNull()
            .Property(x => x.ProcessedOnUtc)
            .Property(x => x.Status).IsNotNull()
            .Property(x => x.RetryCount).IsNotNull()
            .Property(x => x.LastError).HasLength(2000);

        builder.Build();
        return schema;
    }
}
