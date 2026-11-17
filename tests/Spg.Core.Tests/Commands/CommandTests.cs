using Spg.Core.Commands;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Serialization;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Commands;

public sealed class CommandTests
{
    [Fact]
    public void SetLaw_EnablesAndDisables()
    {
        var w = new TestWorld();
        Assert.True(new SetLawCommand(WorshipLaw.Key, true).Apply(w.Ctx));
        Assert.True(w.State.IsLawActive(WorshipLaw.Key));
        Assert.False(new SetLawCommand(WorshipLaw.Key, true).Apply(w.Ctx));
        Assert.Single(w.EventsOf<CommandRejected>());
        Assert.True(new SetLawCommand(WorshipLaw.Key, false).Apply(w.Ctx) is true && !w.State.IsLawActive(WorshipLaw.Key));
    }

    [Fact]
    public void FrequentDecrees_CostFaith_ButOneTickIsOneDecree()
    {
        var w = new TestWorld();
        var v = w.AddVillager(setup: x => x.Traits.Faith = 0.8);
        new SetLawCommand(WorshipLaw.Key, true).Apply(w.Ctx);
        new SetLawCommand(RestDayLaw.Key, true).Apply(w.Ctx);
        Assert.Equal(0.8, v.Traits.Faith, 6);

        w.State.CommandBatch++; // a later decision
        new SetLawCommand(RestDayLaw.Key, false).Apply(w.Ctx);
        Assert.True(v.Traits.Faith < 0.8);
        Assert.True(w.EventsOf<LawChanged>().Last().FaithLost > 0);
    }

    [Fact]
    public void Bless_AddsFood_AndHappinessNearby_AndCostsPower()
    {
        var w = new TestWorld(food: 0);
        w.State.DivinePower = 100;
        var near = w.AddVillager(setup: x => { x.Tile = new TilePos(10, 10); x.Needs.Happiness = 50; });
        var far = w.AddVillager(setup: x => { x.Tile = new TilePos(40, 40); x.Needs.Happiness = 50; });
        Assert.True(new BlessCommand(new TilePos(10, 10)).Apply(w.Ctx));
        Assert.Equal(w.Config.DivinePower.BlessFood + (2 * w.Config.DivinePower.BlessFoodPerVillager), w.State.Food, 6);
        Assert.True(near.Needs.Happiness > 50);
        Assert.Equal(50, far.Needs.Happiness);
        Assert.Equal(100 - w.Config.DivinePower.BlessCost, w.State.DivinePower, 6);
    }

    [Fact]
    public void Bless_WithoutPower_IsRejected()
    {
        var w = new TestWorld(food: 0);
        w.State.DivinePower = 0;
        Assert.False(new BlessCommand(new TilePos(0, 0)).Apply(w.Ctx));
        Assert.Equal(0, w.State.Food);
        Assert.Single(w.EventsOf<CommandRejected>());
    }

    [Fact]
    public void Smite_KillsTarget_RecordsRuleBreaking_AndScaresOthers()
    {
        var w = new TestWorld();
        w.State.DivinePower = 100;
        var sinner = w.AddVillager(setup: x => { x.LawsBroken = 2; x.LastLawBroken = RestDayLaw.Key; x.LastLawBrokenTick = 0; });
        var witness = w.AddVillager(setup: x => x.Traits.Obedience = 0.5);
        w.State.Tick = 10;
        Assert.True(new SmiteCommand(sinner.Id).Apply(w.Ctx));
        Assert.Equal(DeathCause.Smitten, sinner.PendingDeath);
        Assert.True(witness.Traits.Obedience > 0.5);
        var e = Assert.Single(w.EventsOf<VillagerSmitten>());
        Assert.True(e.BrokeLawRecently);
        Assert.Equal(RestDayLaw.Key, e.LastLawBroken);
    }

    [Fact]
    public void Smite_Innocent_IsRecordedAsSuch()
    {
        var w = new TestWorld();
        w.State.DivinePower = 100;
        var innocent = w.AddVillager();
        new SmiteCommand(innocent.Id).Apply(w.Ctx);
        Assert.False(Assert.Single(w.EventsOf<VillagerSmitten>()).BrokeLawRecently);
    }

    [Fact]
    public void Smite_UnknownVillager_IsRejected()
    {
        var w = new TestWorld();
        w.State.DivinePower = 100;
        Assert.False(new SmiteCommand(999).Apply(w.Ctx));
        Assert.Equal(100, w.State.DivinePower);
    }

    [Fact]
    public void Inspire_SetsTemporaryObedience()
    {
        var w = new TestWorld();
        w.State.DivinePower = 100;
        var v = w.AddVillager(setup: x => x.Tile = new TilePos(5, 5));
        Assert.True(new InspireCommand(new TilePos(5, 5)).Apply(w.Ctx));
        Assert.True(v.InspiredUntilHour > w.Ctx.Hour);
    }

    [Fact]
    public void Reset_WipesEveryone_EndsRunOnce()
    {
        var sim = new Simulation(TestConfig.Default, 5);
        sim.Run(sim.Clock.TicksPerYear * 5);
        var ended = new List<RunEnded>();
        var died = 0;
        sim.Events.Subscribe<RunEnded>(ended.Add);
        sim.Events.Subscribe<VillagerDied>(e => died += e.Cause == DeathCause.Reset ? 1 : 0);
        var population = sim.State.Population;

        sim.Enqueue(new ResetCommand());
        sim.Enqueue(new ResetCommand());
        sim.Tick();
        sim.Tick();

        Assert.Equal(0, sim.State.Population);
        Assert.True(sim.State.RunEnded);
        Assert.Equal(population, died);
        var e = Assert.Single(ended);
        Assert.Equal(RunEndReason.Reset, e.Reason);
    }

    [Fact]
    public void WhileTimeStandsStill_EveryCommandButTheReset_IsRejected_AndLeavesNoRecord()
    {
        // Pause = look, not answer (design-v0.2 §2.4; reverses D25/D42).
        var sim = new Simulation(TestConfig.Default, 4);
        sim.Run(100);
        sim.State.DivinePower = sim.Config.DivinePower.Max;
        var tick = sim.State.Tick;
        var population = sim.State.Population;
        var food = sim.State.Food;
        var rejected = new List<CommandRejected>();
        sim.Events.Subscribe<CommandRejected>(rejected.Add);

        sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        sim.Enqueue(new InspireCommand(sim.Layout.Plaza));
        sim.Enqueue(new SmiteCommand(sim.State.Villagers[0].Id));
        sim.Enqueue(new SetLawCommand(WorshipLaw.Key, true));
        sim.Enqueue(new AnswerDemandCommand(1, "grant"));
        sim.ApplyPendingCommands();

        Assert.Equal(5, rejected.Count);
        Assert.All(rejected, r => Assert.Equal(Simulation.TimeStandsStill, r.Reason));
        Assert.Equal(0, sim.PendingCommands);
        Assert.Equal(tick, sim.State.Tick);
        Assert.Equal(sim.Config.DivinePower.Max, sim.State.DivinePower);
        Assert.Equal(population, sim.State.Population);
        Assert.Equal(food, sim.State.Food);
        Assert.Empty(sim.State.ActiveLaws);
        Assert.Empty(sim.State.Log.BySource(Spg.Core.Judgment.ActionSource.Player));
    }

    [Fact]
    public void TheReset_WhileTimeStandsStill_EndsTheRunAtOnce_AndTheRestIsRejected()
    {
        var sim = new Simulation(TestConfig.Default, 4);
        sim.Run(100);
        var tick = sim.State.Tick;
        var rejected = new List<CommandRejected>();
        sim.Events.Subscribe<CommandRejected>(rejected.Add);

        sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        sim.Enqueue(new ResetCommand());
        sim.ApplyPendingCommands();

        Assert.True(sim.State.RunEnded);
        Assert.Equal(tick, sim.State.Tick);
        Assert.Equal(RunEndReason.Reset, sim.Summary!.EndReason);
        Assert.Single(rejected);
        Assert.Empty(sim.State.Log.OfKind(Spg.Core.Runs.TownActionKinds.Bless));
    }

    [Fact]
    public void ALostTown_RejectsEveryCommandButTheReset()
    {
        var sim = new Simulation(TestConfig.Default, 4);
        sim.Run(100);
        sim.State.DivinePower = sim.Config.DivinePower.Max;
        sim.State.IsLost = true;
        var rejected = new List<CommandRejected>();
        sim.Events.Subscribe<CommandRejected>(rejected.Add);
        var population = sim.State.Population;

        sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        sim.Enqueue(new InspireCommand(sim.Layout.Plaza));
        sim.Enqueue(new SmiteCommand(sim.State.Villagers[0].Id));
        sim.Enqueue(new SetLawCommand(WorshipLaw.Key, true));
        sim.Tick();

        Assert.Equal(4, rejected.Count);
        Assert.All(rejected, r => Assert.Equal(Simulation.NoLongerHeard, r.Reason));
        Assert.Equal(sim.Config.DivinePower.Max, sim.State.DivinePower);
        Assert.True(sim.State.Population <= population);
        Assert.Empty(sim.State.ActiveLaws);
        Assert.Empty(sim.State.Log.BySource(Spg.Core.Judgment.ActionSource.Player));

        sim.Enqueue(new ResetCommand());
        sim.Tick();
        Assert.True(sim.State.RunEnded);
        Assert.Equal(RunEndReason.Reset, sim.Summary!.EndReason);
    }

    [Fact]
    public void APausedSmite_IsRejected_AndTheVillagerLives()
    {
        var sim = new Simulation(TestConfig.Default, 4);
        sim.Run(100);
        var target = sim.State.Villagers[0].Id;
        sim.Enqueue(new SmiteCommand(target));
        sim.ApplyPendingCommands();
        Assert.NotNull(sim.Context.FindVillager(target));
    }

    [Fact]
    public void Determinism_WithCommands()
    {
        string Play()
        {
            var sim = new Simulation(TestConfig.Default, 77);
            for (var t = 0; t < 5000; t++)
            {
                switch (t)
                {
                    // All before the town is lost (after that only THE RESET is heard).
                    case 10: sim.Enqueue(new SetLawCommand(WorshipLaw.Key, true)); break;
                    case 300: sim.Enqueue(new BlessCommand(sim.Layout.Plaza)); break;
                    case 600: sim.Enqueue(new SetLawCommand(NoStealingLaw.Key, true)); break;
                    case 900: sim.Enqueue(new SmiteCommand(sim.State.Villagers[^1].Id)); break;
                    case 1200: sim.Enqueue(new InspireCommand(sim.Layout.Plaza)); break;
                }

                sim.Tick();
            }

            Assert.Equal(1, sim.State.Log.Count(Spg.Core.Runs.TownActionKinds.Smite));
            Assert.Equal(1, sim.State.Stats.DeathsByCause.GetValueOrDefault(DeathCause.Smitten));
            Assert.Equal(2, sim.State.Log.Count(Spg.Core.Runs.TownActionKinds.Decree));
            return TownStateSerializer.Serialize(sim.State);
        }

        Assert.Equal(Play(), Play());
    }
}
