namespace FastOutbox.Core.Options;

public sealed class FastOutboxOptions {
    public int ChannelCapacity { get; set; } = 10_000;
    public int RecoveryBatchSize { get; set; } = 500;
    public int MaxRetryCount { get; set; } = 3;
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(5);
}
