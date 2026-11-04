using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Tests;

public sealed class EventBusTests
{
    [Fact]
    public void Subscriber_ReceivesMatchingEvents_Only()
    {
        var bus = new EventBus();
        var born = 0;
        bus.Subscribe<VillagerBorn>(_ => born++);
        bus.Publish(new VillagerBorn(1, 1, 2, 3));
        bus.Publish(new HouseBuilt(1, 1, new TilePos(0, 0)));
        Assert.Equal(1, born);
    }

    [Fact]
    public void InterfaceSubscriber_ReceivesEverything()
    {
        var bus = new EventBus();
        var all = new List<IDomainEvent>();
        bus.Subscribe<IDomainEvent>(all.Add);
        bus.Publish(new VillagerBorn(1, 1, 2, 3));
        bus.Publish(new RunEnded(5, RunEndReason.Reset));
        Assert.Equal(2, all.Count);
    }

    [Fact]
    public void Dispose_Unsubscribes()
    {
        var bus = new EventBus();
        var count = 0;
        var handle = bus.Subscribe<VillagerBorn>(_ => count++);
        handle.Dispose();
        handle.Dispose();
        bus.Publish(new VillagerBorn(1, 1, 2, 3));
        Assert.Equal(0, count);
    }
}
