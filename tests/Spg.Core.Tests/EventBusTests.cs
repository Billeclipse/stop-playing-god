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
    public void ThrowingHandler_DoesNotStopTheOthers_AndIsReported()
    {
        var errors = new List<Exception>();
        var bus = new EventBus((ex, _) => errors.Add(ex));
        var delivered = 0;
        bus.Subscribe<VillagerBorn>(_ => throw new InvalidOperationException("boom"));
        bus.Subscribe<VillagerBorn>(_ => delivered++);
        bus.Publish(new VillagerBorn(1, 1, 2, 3));
        Assert.Equal(1, delivered);
        Assert.Single(errors);
        Assert.Equal(1, bus.HandlerErrors);
    }

    [Fact]
    public void WithoutErrorCallback_DeliveryCompletes_ThenTheErrorIsRethrown()
    {
        var bus = new EventBus();
        var delivered = 0;
        bus.Subscribe<VillagerBorn>(_ => throw new InvalidOperationException("boom"));
        bus.Subscribe<VillagerBorn>(_ => delivered++);
        Assert.Throws<InvalidOperationException>(() => bus.Publish(new VillagerBorn(1, 1, 2, 3)));
        Assert.Equal(1, delivered);
    }

    [Fact]
    public void ABrokenObserver_CannotAbortATick()
    {
        var bus = new EventBus((_, _) => { });
        var sim = new Simulation(Spg.Core.Tests.Support.TestConfig.Default, new Spg.Core.Randomness.SeededRandom(3), bus, 3);
        bus.Subscribe<IDomainEvent>(_ => throw new InvalidOperationException("visual bug"));
        sim.Run(sim.Clock.TicksPerYear * 3);
        Assert.Equal(sim.Clock.TicksPerYear * 3, sim.State.Tick);
        Assert.True(bus.HandlerErrors > 0);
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
