using Spg.Core.Commands;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Serialization;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests;

/// <summary>A saved run must continue exactly as if it had never stopped (RNG, queued commands, Reset facts…).</summary>
public sealed class SaveLoadTests
{
    private static void Script(Simulation sim, long tick)
    {
        switch (tick)
        {
            case 10: sim.Enqueue(new SetLawCommand(WorshipLaw.Key, true)); break;
            case 400: sim.Enqueue(new BlessCommand(sim.Layout.Plaza)); break;
            case 1000:
                // Queued right before the save: must survive it.
                sim.Enqueue(new SetLawCommand(RestDayLaw.Key, true));
                sim.Enqueue(new InspireCommand(sim.Layout.Plaza));
                break;
            case 1500: sim.Enqueue(new SmiteCommand(sim.State.Villagers[^1].Id)); break;
        }
    }

    private static void Play(Simulation sim, long until)
    {
        while (sim.State.Tick < until)
        {
            Script(sim, sim.State.Tick);
            sim.Tick();
        }
    }

    [Fact]
    public void Run1000_SaveLoad_Run1000_EqualsRun2000()
    {
        var straight = new Simulation(TestConfig.Default, 21);
        Play(straight, 2000);

        var first = new Simulation(TestConfig.Default, 21);
        Play(first, 1000);
        Script(first, 1000);
        Assert.Equal(2, first.PendingCommands);
        var saved = TownStateSerializer.Serialize(first.State);

        var resumed = Simulation.Restore(TestConfig.Default, TownStateSerializer.Deserialize(saved));
        Assert.Equal(2, resumed.PendingCommands);
        while (resumed.State.Tick < 2000)
        {
            if (resumed.State.Tick != 1000)
            {
                Script(resumed, resumed.State.Tick);
            }

            resumed.Tick();
        }

        Assert.Equal(TownStateSerializer.Serialize(straight.State), TownStateSerializer.Serialize(resumed.State));
    }

    [Fact]
    public void Restore_Throws_ForAStateFromANonStatefulRandom()
    {
        var sim = new Simulation(TestConfig.Default, new FixedRandom(0.5), new Spg.Core.Events.EventBus(), seed: 5);
        sim.Run(50);
        Assert.False(sim.State.RngStateValid);

        // The flag survives saving, so a loaded copy is refused too instead of silently diverging.
        var loaded = TownStateSerializer.Deserialize(TownStateSerializer.Serialize(sim.State));
        var error = Assert.Throws<InvalidOperationException>(() => Simulation.Restore(TestConfig.Default, loaded));
        Assert.Contains("IStatefulRandom", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Restore_Accepts_AStateFromTheSeededRandom()
    {
        var sim = new Simulation(TestConfig.Default, 5);
        sim.Run(50);
        Assert.True(sim.State.RngStateValid);
        Assert.Equal(50, Simulation.Restore(TestConfig.Default, sim.State).State.Tick);
    }

    [Fact]
    public void ASaveFromBeforePrayersExisted_StillLoads_AndPrayersStartWhenDue()
    {
        var sim = new Simulation(TestConfig.Default, 23);
        sim.Run(sim.Clock.TicksPerYear * 14);
        var json = System.Text.Json.Nodes.JsonNode.Parse(TownStateSerializer.Serialize(sim.State))!.AsObject();
        Assert.True(json.Remove("petitions") & json.Remove("nextPetitionTick") & json.Remove("nextPetitionId"));

        var resumed = Simulation.Restore(TestConfig.Default, TownStateSerializer.Deserialize(json.ToJsonString()));
        Assert.Empty(resumed.State.Petitions);
        Assert.Null(resumed.State.NextPetitionTick);
        var raised = 0;
        resumed.Events.Subscribe<Spg.Core.Events.PetitionRaised>(_ => raised++);
        resumed.Run(resumed.Clock.TicksPerYear * 10);
        Assert.True(raised > 0, "an old save past the first prayer year never raised a prayer");
        Assert.All(resumed.State.Petitions, p => Assert.True(p.Id >= 1));
    }

    [Fact]
    public void RestoredEndedRun_HasTheSameVerdict()
    {
        var sim = new Simulation(TestConfig.Default, 22);
        sim.Run(sim.Clock.TicksPerYear * 5);
        sim.Enqueue(new ResetCommand());
        sim.Tick();

        var restored = Simulation.Restore(TestConfig.Default, TownStateSerializer.Deserialize(TownStateSerializer.Serialize(sim.State)));
        Assert.Equal(sim.Verdict!.Title, restored.Verdict!.Title);
        Assert.Equal(sim.Verdict.Reasons, restored.Verdict.Reasons);
        Assert.Equal(RunEndReason.Reset, restored.Summary!.EndReason);
        Assert.NotNull(restored.State.Reset);
    }
}
