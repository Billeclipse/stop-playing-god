using Spg.Core.Commands;
using Spg.Core.Demands;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Serialization;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>
/// The demand queue in a real town: one cadence that speeds up as the town grows, never more than maxOpen cards, the
/// Verdict hearing of every judged choice, determinism and save/load with demands and echoes in flight.
/// </summary>
public sealed class DemandCadenceTests
{
    [Fact]
    public void TheInterval_ShrinksOnALogScale_FromTheSmallTownToTheBigOne()
    {
        var d = TestConfig.Default.Demands;
        Assert.Equal(d.IntervalYearsAtMin, d.IntervalYears(1), 6);
        Assert.Equal(d.IntervalYearsAtMin, d.IntervalYears(d.RampMinPopulation), 6);
        Assert.Equal(d.IntervalYearsAtMax, d.IntervalYears(d.RampMaxPopulation), 6);
        Assert.Equal(d.IntervalYearsAtMax, d.IntervalYears(5000), 6);
        var previous = double.MaxValue;
        for (var people = d.RampMinPopulation; people <= d.RampMaxPopulation; people += 7)
        {
            var interval = d.IntervalYears(people);
            Assert.True(interval <= previous);
            previous = interval;
        }
    }

    [Fact]
    public void NoDemand_BeforeTheFirstYears()
    {
        var sim = new Simulation(TestConfig.Default, 5);
        var raised = new List<long>();
        sim.Events.Subscribe<Events.DemandRaised>(e => raised.Add(e.Tick));
        sim.Run(sim.Clock.TicksPerYear * 30);
        Assert.NotEmpty(raised);
        Assert.True(raised[0] >= TestConfig.Default.Demands.FirstAfterYears * sim.Clock.TicksPerYear);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(11)]
    public void AnUnansweringGod_NeverHasMoreThanMaxOpenCards(long seed)
    {
        var sim = new Simulation(TestConfig.Default, seed);
        sim.Enqueue(new SetLawCommand(NoStealingLaw.Key, true));
        sim.Enqueue(new SetLawCommand(RestDayLaw.Key, true));
        var most = 0;
        while (!sim.State.RunEnded && sim.State.Tick < sim.Clock.TicksPerYear * 60)
        {
            sim.Tick();
            most = Math.Max(most, sim.State.Demands.Count);
            Assert.True(sim.State.Demands.Count <= sim.Config.Demands.MaxOpen);
        }

        Assert.Equal(sim.Config.Demands.MaxOpen, most);
    }

    [Fact]
    public void WithAllLaws_EveryKindOfCard_ComesInMostTowns()
    {
        const int towns = 8;
        var seen = new HashSet<string>[towns];
        Parallel.For(0, towns, i =>
        {
            var sim = new Simulation(TestConfig.Default, 800 + i);
            foreach (var law in sim.Config.Laws.Definitions)
            {
                sim.Enqueue(new SetLawCommand(law.Id, true));
            }

            var kinds = seen[i] = [];
            sim.Events.Subscribe<Events.DemandRaised>(e => kinds.Add(e.Kind));
            sim.Run(sim.Clock.TicksPerYear * 70);
        });
        foreach (var kind in Spg.Core.Demands.DemandKinds.All.Select(k => k.Id))
        {
            Assert.InRange(seen.Count(s => s.Contains(kind)), towns / 2, towns);
        }
    }

    [Fact]
    public void EveryJudgedChoice_ReachesTheLog_SilenceAsTheWorldsChoice()
    {
        var sim = new Simulation(TestConfig.Default, 3);
        sim.Enqueue(new SetLawCommand(NoStealingLaw.Key, true));
        var timedOut = 0;
        sim.Events.Subscribe<Events.DemandTimedOut>(e => timedOut += e.Kind == Petition.KindName ? 0 : 1);
        sim.Run(sim.Clock.TicksPerYear * 45);

        var choices = sim.State.Log.OfKind(TownActionKinds.Choice).ToList();
        Assert.Equal(timedOut, choices.Count);
        Assert.All(choices, c =>
        {
            Assert.Equal(ActionSource.World, c.Source);
            Assert.True(c.HasTag(TownActionKinds.SilentTag));
            Assert.Single(new[] { TownActionKinds.RightTag, TownActionKinds.WrongTag, TownActionKinds.NeutralTag }, c.HasTag);
        });
    }

    [Fact]
    public void SameSeedAndCommands_SameDemands_AndASaveWithDemandsAndEchoesInFlight_ResumesExactly()
    {
        static Simulation Play(long years, Simulation? sim = null)
        {
            sim ??= new Simulation(TestConfig.Default, 9);
            var until = sim.Clock.TicksPerYear * years;
            while (sim.State.Tick < until && !sim.State.RunEnded)
            {
                if (sim.State.Tick == 0)
                {
                    sim.Enqueue(new SetLawCommand(NoStealingLaw.Key, true));
                }

                // Pardon every case the tick it opens: greedy culprits leave echoes behind.
                foreach (var trial in sim.State.Demands.All<Trial>().Where(t => t.RaisedTick == sim.State.Tick - 1))
                {
                    sim.Enqueue(new AnswerDemandCommand(trial.Id, Trial.PardonOption));
                }

                sim.Tick();
            }

            return sim;
        }

        var straight = Play(50);
        var first = Play(32);
        Assert.True(first.State.Demands.Count > 0 || first.State.Echoes.Count > 0, "nothing in flight at the save point");
        var saved = TownStateSerializer.Serialize(first.State);
        var resumed = Play(50, Simulation.Restore(TestConfig.Default, TownStateSerializer.Deserialize(saved)));
        Assert.Equal(TownStateSerializer.Serialize(straight.State), TownStateSerializer.Serialize(resumed.State));
        Assert.Equal(TownStateSerializer.Serialize(straight.State), TownStateSerializer.Serialize(Play(50).State));
    }

    [Fact]
    public void TheInspectorsHomeLine_CountsResidentsAgainstCapacity()
    {
        var w = new TestWorld();
        var house = w.AddHouse();
        Villager? first = null;
        for (var i = 0; i < 7; i++)
        {
            first ??= w.AddVillager(homeId: house.Id);
            if (i > 0)
            {
                w.AddVillager(homeId: house.Id);
            }
        }

        Assert.Equal((7, house.Capacity), DemandFacts.Home(w.Ctx, first!));
        Assert.Null(DemandFacts.Home(w.Ctx, w.AddVillager()));
    }
}
