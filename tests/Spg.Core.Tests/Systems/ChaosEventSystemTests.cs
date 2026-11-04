using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class ChaosEventSystemTests
{
    [Fact]
    public void AtMaxChaos_RiotFireAndDefiance_AllHappen()
    {
        var w = new TestWorld(random: new FixedRandom(0));
        var a = w.AddHouse();
        w.AddHouse();
        for (var i = 0; i < 5; i++)
        {
            w.AddVillager(homeId: a.Id, setup: v => v.Needs.Happiness = 80);
        }

        w.State.Chaos = 100;
        w.SetTime(2, 0);
        w.Run(new ChaosEventSystem());

        Assert.Single(w.EventsOf<RiotBroke>());
        Assert.Single(w.EventsOf<HouseBurned>());
        Assert.Single(w.EventsOf<DefianceSpread>());
        Assert.Single(w.State.Houses);
        Assert.True(w.State.DefiantUntilHour > w.Ctx.Hour);
        Assert.All(w.State.Villagers, v => Assert.True(v.Needs.Happiness < 80));
    }

    [Fact]
    public void LowChaos_NothingHappens()
    {
        var w = new TestWorld(random: new FixedRandom(0));
        w.AddHouse();
        w.AddHouse();
        w.AddVillager();
        w.State.Chaos = 10;
        w.SetTime(2, 0);
        w.Run(new ChaosEventSystem());
        Assert.Empty(w.Recorded);
    }

    [Fact]
    public void Events_OnlyRollAtStartOfDay()
    {
        var w = new TestWorld(random: new FixedRandom(0));
        w.AddHouse();
        w.AddHouse();
        w.AddVillager();
        w.State.Chaos = 100;
        w.SetTime(2, 13);
        w.Run(new ChaosEventSystem());
        Assert.Empty(w.Recorded);
    }
}
