using FastOutbox.Abstractions.Events;
using FastOutbox.Abstractions.Storage;
using FastOutbox.Core.Options;
using FastOutbox.Core.Queue;
using FastOutbox.Core.Serialization;
using FastOutbox.Tests.TestFixtures;
using Microsoft.Extensions.Options;

namespace FastOutbox.Tests.Unit;

public sealed class SerializerAndQueueTests {
    [Fact]
    public void Serialize_ShouldPreserveDerivedEventProperties_WhenPassedAsInterface() {
        // Arrange
        var serializer = new SystemTextJsonOutboxSerializer();
        IEvent @event = new SampleTestEvent(Guid.NewGuid(), "Kurumsal Kütüphane");

        // Act
        var json = serializer.Serialize(@event);
        var deserialized = serializer.Deserialize(json, typeof(SampleTestEvent)) as SampleTestEvent;

        // Assert
        Assert.NotNull(deserialized);
        Assert.Equal("Kurumsal Kütüphane", deserialized.Name);
        Assert.Equal(((SampleTestEvent)@event).ItemId, deserialized.ItemId);
    }

    [Fact]
    public async Task Queue_ShouldDeliverMessagesInFifoOrder() {
        // Arrange
        var options = Options.Create(new FastOutboxOptions { ChannelCapacity = 10 });
        var queue = new ChannelOutboxQueue(options);

        var msg1 = new OutboxMessage { EventType = "T1", Payload = "P1" };
        var msg2 = new OutboxMessage { EventType = "T2", Payload = "P2" };

        await queue.EnqueueAsync(msg1);
        await queue.EnqueueAsync(msg2);

        // Act
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var results = new List<OutboxMessage>();

        await foreach (var item in queue.DequeueAllAsync(cts.Token)) {
            results.Add(item);
            if (results.Count == 2)
                break;
        }

        // Assert
        Assert.Equal(2, results.Count);
        Assert.Equal(msg1.Id, results[0].Id);
        Assert.Equal(msg2.Id, results[1].Id);
    }
}
