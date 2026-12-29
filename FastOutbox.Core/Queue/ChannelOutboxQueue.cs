using System.Threading.Channels;
using FastOutbox.Abstractions.Queue;
using FastOutbox.Abstractions.Storage;
using FastOutbox.Core.Options;
using Microsoft.Extensions.Options;

namespace FastOutbox.Core.Queue;

public sealed class ChannelOutboxQueue : IOutboxQueue {
    private readonly Channel<OutboxMessage> _channel;

    public ChannelOutboxQueue(IOptions<FastOutboxOptions> options) {
        var boundedOptions = new BoundedChannelOptions(options.Value.ChannelCapacity) {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        };

        _channel = Channel.CreateBounded<OutboxMessage>(boundedOptions);
    }

    public ValueTask EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken = default)
        => _channel.Writer.WriteAsync(message, cancellationToken);

    public IAsyncEnumerable<OutboxMessage> DequeueAllAsync(CancellationToken cancellationToken = default)
        => _channel.Reader.ReadAllAsync(cancellationToken);
}
