using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class ChaosSystemTests
{
    private static TestWorld CrowdedHungryTown()
    {
        var w = new TestWorld();
        var house = w.AddHouse().Id;
        for (var i = 0; i < 30; i++)
        {
            w.AddVillager(homeId: house, setup: v => { v.Needs.Hunger = 90; v.Needs.Happiness = 10; });
        }

        return w;
    }

    [Fact]
    public void CrowdedHungryTown_ChaosRises_AndThresholdsFire()
    {
        var w = CrowdedHungryTown();
        for (var i = 0; i < 400; i++)
        {
            w.Run(new ChaosSystem());
            w.State.Tick++;
        }

        Assert.True(w.State.Chaos >= 99.9, $"chaos {w.State.Chaos}");
        var crossed = w.EventsOf<ChaosThresholdCrossed>().Where(e => e.Rising).Select(e => e.Level).ToList();
        Assert.Equal(w.Config.Chaos.Thresholds, crossed);
        Assert.Single(w.EventsOf<TownLost>());
        Assert.True(w.State.TownLost);
    }

    [Fact]
    public void Chaos_DriftsGradually()
    {
        var w = CrowdedHungryTown();
        w.Run(new ChaosSystem());
        Assert.InRange(w.State.Chaos, 0.0001, w.Config.Chaos.DriftPerHour * w.Config.Time.HoursPerTick + 1e-9);
    }

    [Fact]
    public void ComfortableTown_HasNoChaos()
    {
        var w = new TestWorld();
        w.AddVillager(homeId: w.AddHouse().Id, setup: v => { v.Needs.Hunger = 0; v.Needs.Happiness = 90; });
        w.Run(new ChaosSystem());
        Assert.Equal(0, w.State.Chaos);
    }

    [Fact]
    public void FallingChaos_PublishesFallingCrossing()
    {
        var w = new TestWorld();
        w.AddVillager(homeId: w.AddHouse().Id, setup: v => { v.Needs.Hunger = 0; v.Needs.Happiness = 90; });
        w.State.Chaos = w.Config.Chaos.Thresholds[0] + 0.1;
        w.State.ChaosBand = 0;
        w.Run(new ChaosSystem());
        var e = Assert.Single(w.EventsOf<ChaosThresholdCrossed>());
        Assert.False(e.Rising);
    }
}
