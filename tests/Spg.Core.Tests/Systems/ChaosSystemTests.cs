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
    public void LostLatch_IsForGood_AndSufferingCountsFromThen()
    {
        var w = new TestWorld();
        w.AddVillager(homeId: w.AddHouse().Id, setup: v => { v.Needs.Hunger = 0; v.Needs.Happiness = 90; });
        var cfg = w.Config.Chaos;
        var lost = 0;
        w.Events.Subscribe<TownLost>(_ => lost++);

        void TickAt(double chaos)
        {
            w.State.Chaos = chaos;
            w.Ctx.BeginTick();
            // Only the latch: feed the chaos level directly (Update would drift it toward this calm town's target).
            ChaosSystem.UpdateLost(w.Ctx);
            w.State.Tick++;
        }

        TickAt(cfg.LostLevel - 1);
        Assert.False(w.State.TownLost);
        TickAt(cfg.LostLevel);
        TickAt(10);
        TickAt(0);

        Assert.True(w.State.TownLost, "playtest round 4: a lost town stays lost");
        Assert.Equal(1, lost);
        Assert.Equal(3, w.State.LostTicks);
        Assert.Equal(1, w.State.FirstLostTick);
    }

    [Fact]
    public void ALostTown_StaysAtTheLostLevel_HoweverQuietItGets()
    {
        // One calm, fed, happy survivor: the target is near zero, and chaos used to drift down to it.
        var w = new TestWorld();
        w.AddVillager(homeId: w.AddHouse().Id, setup: v => { v.Needs.Hunger = 0; v.Needs.Happiness = 90; });
        var lost = w.Config.Chaos.LostLevel;
        w.Ctx.BeginTick();
        Assert.True(ChaosSystem.Target(w.Ctx) < 10, $"target {ChaosSystem.Target(w.Ctx):F1}");
        w.State.Chaos = lost;
        w.State.IsLost = true;
        w.State.ChaosBand = w.Config.Chaos.Thresholds.Count - 1;
        for (var i = 0; i < 500; i++)
        {
            w.Run(new ChaosSystem());
            w.State.Tick++;
        }

        Assert.True(w.State.IsLost);
        Assert.Equal(lost, w.State.Chaos);
        Assert.Equal(500, w.State.LostTicks);
        Assert.Empty(w.EventsOf<ChaosThresholdCrossed>());
    }

    [Fact]
    public void Chaos_DriftsGradually()
    {
        var w = CrowdedHungryTown();
        w.Run(new ChaosSystem());
        Assert.InRange(w.State.Chaos, 0.0001, w.Config.Chaos.DriftPerHour * w.Config.Time.HoursPerTick + 1e-9);
    }

    [Fact]
    public void SizeFactor_GrowsWithTheTown()
    {
        var cfg = TestConfig.Default.Chaos;
        Assert.Equal(cfg.MinSizeFactor, ChaosSystem.SizeFactor(cfg, 2), 6);
        Assert.True(ChaosSystem.SizeFactor(cfg, 20) < ChaosSystem.SizeFactor(cfg, 100));
        Assert.Equal(1, ChaosSystem.SizeFactor(cfg, (int)cfg.SizeReferencePopulation * 2), 6);
    }

    [Fact]
    public void HungryVillagers_RaiseChaos_ButAverageHungerAlone_DoesNot()
    {
        double Target(double hungerOfHalf)
        {
            var w = new TestWorld();
            var house = w.AddHouse().Id;
            for (var i = 0; i < 4; i++)
            {
                w.AddVillager(homeId: house, setup: v => { v.Needs.Hunger = i < 2 ? hungerOfHalf : 0; v.Needs.Happiness = 90; });
            }

            w.Ctx.BeginTick();
            return ChaosSystem.Target(w.Ctx);
        }

        Assert.Equal(0, Target(50), 6);
        Assert.True(Target(90) > 10);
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
