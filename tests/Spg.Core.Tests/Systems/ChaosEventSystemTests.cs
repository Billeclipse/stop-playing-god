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

    /// <summary>A lost town (riots certain, nothing else) that has been lost for <paramref name="days"/> days.</summary>
    private static TestWorld LostTown(double days, int adults, int children, double value = 0.5)
    {
        var chaos = TestConfig.Default.Chaos;
        var config = TestConfig.Default with
        {
            Chaos = chaos with
            {
                Riot = chaos.Riot with { DailyChance = 1 },
                Fire = chaos.Fire with { DailyChance = 0 },
                Defiance = chaos.Defiance with { DailyChance = 0 },
            },
        };
        var w = new TestWorld(config, new FixedRandom(value));
        var home = w.AddHouse().Id;
        w.AddHouse();
        for (var i = 0; i < adults; i++)
        {
            w.AddVillager(homeId: home);
        }

        for (var i = 0; i < children; i++)
        {
            w.AddVillager(ageYears: 4, homeId: home);
        }

        w.State.Chaos = 100;
        w.State.IsLost = true;
        w.State.LostTicks = (long)(days * w.Ctx.Clock.TicksPerDay);
        w.SetTime(2, 0);
        return w;
    }

    [Fact]
    public void TheCollapseFactor_IsOne_WhileTheTownStands_AndGrowsByTheDay_OnceItIsLost()
    {
        var growth = TestConfig.Default.Chaos.Collapse.DeathGrowthPerDay;
        Assert.True(growth > 1);

        var standing = new TestWorld();
        standing.State.Chaos = 99;
        standing.State.LostTicks = 1000;
        standing.Ctx.BeginTick();
        Assert.Equal(1, ChaosEventSystem.CollapseFactor(standing.Ctx));

        double At(double days)
        {
            var w = LostTown(days, 1, 0);
            w.Ctx.BeginTick();
            return ChaosEventSystem.CollapseFactor(w.Ctx);
        }

        Assert.Equal(1, At(0), 9);
        Assert.Equal(growth, At(1), 9);
        Assert.Equal(Math.Pow(growth, 10), At(10), 9);
        Assert.True(At(20) > At(19));
    }

    [Fact]
    public void RiotsInALostTown_KillMoreByTheDay_UntilNoGrownUpIsLeft()
    {
        // FixedRandom(0.5): a riot kills exactly when its death chance has passed one half.
        var riot = TestConfig.Default.Chaos.Riot.DeathChance;
        var growth = TestConfig.Default.Chaos.Collapse.DeathGrowthPerDay;
        var daysToHalf = Math.Log(0.5 / riot) / Math.Log(growth);

        var early = LostTown(daysToHalf - 1, adults: 10, children: 3);
        early.Run(new ChaosEventSystem());
        Assert.Equal(0, Assert.Single(early.EventsOf<RiotBroke>()).Deaths);

        var late = LostTown(daysToHalf + 1, adults: 10, children: 3);
        late.Run(new ChaosEventSystem());
        Assert.Equal(10, Assert.Single(late.EventsOf<RiotBroke>()).Deaths);
        Assert.All(late.State.Villagers.Where(v => v.Stage != LifeStage.Child), v => Assert.Equal(DeathCause.Riot, v.PendingDeath));

        // Riots still spare children – they grow up into the same streets.
        Assert.All(late.State.Villagers.Where(v => v.Stage == LifeStage.Child), v => Assert.Null(v.PendingDeath));
    }

    [Fact]
    public void ARiot_IsCertainDeath_LongAfterTheFall_EvenForTheLuckiest()
    {
        var riot = TestConfig.Default.Chaos.Riot.DeathChance;
        var growth = TestConfig.Default.Chaos.Collapse.DeathGrowthPerDay;
        var daysToCertain = Math.Log(1 / riot) / Math.Log(growth);
        var w = LostTown(daysToCertain + 1, adults: 20, children: 0, value: 0.9999);
        w.Run(new ChaosEventSystem());
        Assert.Equal(20, Assert.Single(w.EventsOf<RiotBroke>()).Deaths);
    }

    [Fact]
    public void ATownThatStillStands_RiotsAsBefore_HoweverLongTheRunHasLasted()
    {
        var w = LostTown(0, adults: 10, children: 0);
        w.State.IsLost = false;
        w.State.LostTicks = 0;
        w.State.Tick = w.Ctx.Clock.TicksPerYear * 60;
        w.Run(new ChaosEventSystem());
        Assert.Equal(0, Assert.Single(w.EventsOf<RiotBroke>()).Deaths);
    }

    [Fact]
    public void FiresInALostTown_KillMoreByTheDay()
    {
        var chaos = TestConfig.Default.Chaos;
        var config = TestConfig.Default with
        {
            Chaos = chaos with
            {
                Riot = chaos.Riot with { DailyChance = 0 },
                Fire = chaos.Fire with { DailyChance = 1 },
                Defiance = chaos.Defiance with { DailyChance = 0 },
            },
        };
        var daysToHalf = Math.Log(0.5 / chaos.Fire.DeathChance) / Math.Log(chaos.Collapse.DeathGrowthPerDay);

        int DeathsAfter(double days)
        {
            // FixedRandom(0.5) burns the second of two houses – the one everybody lives in.
            var w = new TestWorld(config, new FixedRandom(0.5));
            w.AddHouse();
            var home = w.AddHouse().Id;
            for (var i = 0; i < 6; i++)
            {
                w.AddVillager(ageYears: i < 4 ? 30 : 4, homeId: home);
            }

            w.State.Chaos = 100;
            w.State.IsLost = true;
            w.State.LostTicks = (long)(days * w.Ctx.Clock.TicksPerDay);
            w.SetTime(2, 0);
            w.Run(new ChaosEventSystem());
            return Assert.Single(w.EventsOf<HouseBurned>()).Deaths;
        }

        Assert.Equal(0, DeathsAfter(Math.Max(0, daysToHalf - 1)));
        Assert.Equal(6, DeathsAfter(daysToHalf + 1));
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
