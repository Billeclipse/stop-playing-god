using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Serialization;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests;

public sealed class SimulationTests
{
    [Fact]
    public void NewRun_StartsWithTheFirstTwo()
    {
        var sim = new Simulation(TestConfig.Default, 1);
        Assert.Equal(2, sim.State.Population);
        Assert.Single(sim.State.Houses);
        var (a, b) = (sim.State.Villagers[0], sim.State.Villagers[1]);
        Assert.Equal(b.Id, a.PartnerId);
        Assert.NotEqual(a.Sex, b.Sex);
        Assert.All(sim.State.Villagers, v => Assert.Equal(LifeStage.Adult, v.Stage));
    }

    [Fact]
    public void Determinism_SameSeed_IdenticalStateAfter5000Ticks()
    {
        var a = new Simulation(TestConfig.Default, 42);
        var b = new Simulation(TestConfig.Default, 42);
        a.Run(5000);
        b.Run(5000);
        Assert.Equal(TownStateSerializer.Serialize(a.State), TownStateSerializer.Serialize(b.State));
    }

    [Fact]
    public void DifferentSeeds_Diverge()
    {
        var a = new Simulation(TestConfig.Default, 1);
        var b = new Simulation(TestConfig.Default, 2);
        a.Run(2000);
        b.Run(2000);
        Assert.NotEqual(TownStateSerializer.Serialize(a.State), TownStateSerializer.Serialize(b.State));
    }

    [Theory]
    [InlineData(42)]
    [InlineData(7)]
    [InlineData(2024)]
    public void Growth_UntouchedTown_PassesTargetWithinWindow(long seed)
    {
        var config = TestConfig.Default;
        var sim = new Simulation(config, seed);
        var limit = sim.Clock.TicksPerYear * config.Targets.GrowthWithinYears;
        while (sim.State.Tick < limit && sim.State.Population <= config.Targets.GrowthPopulation && !sim.State.RunEnded)
        {
            sim.Tick();
        }

        Assert.True(
            sim.State.Population > config.Targets.GrowthPopulation,
            $"Population {sim.State.Population} after {sim.Clock.YearAt(sim.State.Tick)} years");
    }

    [Fact]
    public void Serialization_RoundTrips()
    {
        var sim = new Simulation(TestConfig.Default, 9);
        sim.Run(3000);
        var json = TownStateSerializer.Serialize(sim.State);
        var copy = TownStateSerializer.Deserialize(json);
        Assert.Equal(json, TownStateSerializer.Serialize(copy));
        Assert.Equal(sim.State.Population, copy.Population);
        Assert.True(copy.Population > 2);
    }

    [Fact]
    public void Extinction_EndsRunOnce()
    {
        var sim = new Simulation(TestConfig.Default, 3);
        var ended = 0;
        sim.Events.Subscribe<RunEnded>(_ => ended++);
        foreach (var v in sim.State.Villagers)
        {
            v.PendingDeath = DeathCause.Starvation;
        }

        sim.Run(10);
        Assert.True(sim.State.RunEnded);
        Assert.Equal(1, ended);
        var tick = sim.State.Tick;
        sim.Tick();
        Assert.Equal(tick, sim.State.Tick);
    }
}
