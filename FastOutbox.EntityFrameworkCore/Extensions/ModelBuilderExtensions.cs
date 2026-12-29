using FastOutbox.EntityFrameworkCore.Configurations;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace FastOutbox.EntityFrameworkCore.Extensions;

public static class ModelBuilderExtensions {
    public static ModelBuilder ApplyFastOutboxConfiguration(
        this ModelBuilder modelBuilder,
        string tableName = "OutboxMessages",
        string? schema = null) {
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration(tableName, schema));
        return modelBuilder;
    }
}
