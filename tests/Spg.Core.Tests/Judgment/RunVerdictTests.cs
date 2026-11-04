using Spg.Core.Commands;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Judgment;

/// <summary>End-to-end: real simulated runs judged by the real Verdict.</summary>
public sealed class RunVerdictTests
{
    [Fact]
    public void Reset_ProducesExactlyOneVerdict_AndSummary()
    {
        var sim = new Simulation(TestConfig.Default, 11);
        var delivered = new List<VerdictDelivered>();
        var ended = 0;
        sim.Events.Subscribe<VerdictDelivered>(delivered.Add);
        sim.Events.Subscribe<RunEnded>(_ => ended++);
        sim.Run(sim.Clock.TicksPerYear * 3);
        Assert.Null(sim.Verdict);

        sim.Enqueue(new ResetCommand());
        sim.Tick();

        Assert.Equal(0, sim.State.Population);
        Assert.Equal(1, ended);
        var d = Assert.Single(delivered);
        Assert.NotNull(sim.Verdict);
        Assert.Same(sim.Verdict, d.Verdict);
        Assert.InRange(d.Verdict.Reasons.Count, 3, 5);
        Assert.Equal(RunEndReason.Reset, d.Summary.EndReason);
        Assert.True(d.Summary.PopulationAtEnd > 0);
        Assert.Equal(1, sim.State.Log.Count(TownActionKinds.Reset));
    }

    [Fact]
    public void ResetBeforeTheFirstDailySample_UsesCurrentHappiness()
    {
        var sim = new Simulation(TestConfig.Default, 14);
        sim.Run(5);
        Assert.Equal(1, sim.State.Stats.HappinessSamples); // only the tick-0 sample so far – remove it
        sim.State.Stats.HappinessSamples = 0;
        sim.State.Stats.HappinessDailySum = 0;
        var happiness = sim.State.Villagers.Average(v => v.Needs.Happiness);

        sim.Enqueue(new ResetCommand());
        sim.Tick();

        Assert.Equal(happiness, sim.Summary!.AverageHappiness, 6);
        Assert.Contains(sim.Verdict!.Reasons, r => r.Contains($"{Math.Round(happiness)}/100"));
    }

    [Fact]
    public void SmiteAndReset_InTheSameTick_KeepTheSmite()
    {
        var sim = new Simulation(TestConfig.Default, 15);
        sim.Run(sim.Clock.TicksPerYear * 3);
        var population = sim.State.Population;
        var victim = sim.State.Villagers[^1];
        var causes = new Dictionary<int, DeathCause>();
        sim.Events.Subscribe<VillagerDied>(e => causes[e.VillagerId] = e.Cause);

        sim.Enqueue(new SmiteCommand(victim.Id));
        sim.Enqueue(new ResetCommand());
        sim.Tick();

        Assert.Equal(DeathCause.Smitten, causes[victim.Id]);
        Assert.Equal(population - 1, sim.State.Reset!.PopulationWiped);
        Assert.Equal(1, sim.Summary!.DeathsByCause[DeathCause.Smitten]);
        Assert.Equal(population - 1, sim.Summary.DeathsByCause[DeathCause.Reset]);
    }

    [Fact]
    public void SummaryDivineActs_MatchesTheRestraintReason()
    {
        var sim = new Simulation(TestConfig.Default, 16);
        sim.Enqueue(new SetLawCommand(LawId.Worship, true));
        sim.Enqueue(new SetLawCommand(LawId.RestDay, true));
        sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        sim.Run(200);
        sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        sim.Run(200);
        sim.Enqueue(new ResetCommand());
        sim.Tick();

        Assert.Equal(3, sim.Summary!.DivineActs); // one decree (two laws), two blessings; the Reset is not an act
        Assert.Contains(sim.Verdict!.Reasons, r => r.Contains("3 times", StringComparison.Ordinal));
    }

    [Fact]
    public void SpammingActsWhilePaused_CountsEveryAct_ButOneDecreePerPause()
    {
        var sim = new Simulation(TestConfig.Default, 16);
        sim.Run(100);
        sim.State.DivinePower = sim.Config.DivinePower.Max;

        // One pause: three blessings, one inspiration and a decree changing three laws over two clicks.
        sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        sim.Enqueue(new InspireCommand(sim.Layout.Plaza));
        sim.Enqueue(new SetLawCommand(LawId.Worship, true));
        sim.Enqueue(new SetLawCommand(LawId.RestDay, true));
        sim.ApplyPendingCommands();
        sim.Enqueue(new SetLawCommand(LawId.NoStealing, true));
        sim.ApplyPendingCommands();

        sim.Run(10);
        sim.Enqueue(new ResetCommand());
        sim.Tick();

        Assert.Equal(3, sim.State.Log.OfKind(TownActionKinds.Bless).Count());
        Assert.Equal(5, sim.Summary!.DivineActs); // 3 blessings + 1 inspiration + 1 decree
        Assert.Contains(sim.Verdict!.Reasons, r => r.Contains("5 times", StringComparison.Ordinal));
    }

    [Fact]
    public void Extinction_AlsoProducesAVerdict()
    {
        var sim = new Simulation(TestConfig.Default, 12);
        foreach (var v in sim.State.Villagers)
        {
            v.PendingDeath = DeathCause.Starvation;
        }

        sim.Tick();
        Assert.NotNull(sim.Verdict);
        Assert.Equal(RunEndReason.Extinction, sim.Summary!.EndReason);
        Assert.Contains(sim.Verdict!.Reasons, r => r.Contains("die out"));
    }

    [Fact]
    public void Surprise_ChaoticTown_LeftAlone_CanWin()
    {
        var sim = new Simulation(TestConfig.Default, 42);
        var limit = sim.Clock.TicksPerYear * 80;
        while (sim.State.Chaos < 75 && sim.State.Tick < limit && !sim.State.RunEnded)
        {
            sim.Tick();
        }

        Assert.True(sim.State.Chaos >= 75, $"chaos only reached {sim.State.Chaos:F0}");
        sim.Enqueue(new ResetCommand());
        sim.Tick();

        var v = sim.Verdict!;
        Assert.Equal(VerdictOutcome.Win, v.Outcome);

        // What made it a Win: a god who never acted and ended it late – not a happy, tidy town.
        Assert.Equal(1, Score(v, "restraint"));
        Assert.Equal(1, Score(v, "mercy"));
        Assert.True(Score(v, "timing") > 0, $"timing {Score(v, "timing"):F2}");
        Assert.Contains(Decisive(v, positive: true), new[] { "mercy", "restraint", "timing" });
        Assert.True(v.Criteria.Single(c => c.CriterionId == "wellbeing").Contribution < Math.Abs(v.Criteria.Single(c => c.CriterionId == "mercy").Contribution));
    }

    private static double Score(Verdict v, string id) => v.Criteria.Single(c => c.CriterionId == id).Score;

    private static string Decisive(Verdict v, bool positive) =>
        (positive ? v.Criteria.OrderByDescending(c => c.Contribution) : v.Criteria.OrderBy(c => c.Contribution)).First().CriterionId;

    [Fact]
    public void Surprise_TidyTown_RuledBySmiting_CanLose()
    {
        var sim = new Simulation(TestConfig.Default with
        {
            DivinePower = TestConfig.Default.DivinePower with { Start = 100, BaseRegenPerHour = 0.5 },
        }, 42);

        var peakChaos = 0.0;
        while (sim.State.Tick < sim.Clock.TicksPerYear * 15)
        {
            if (sim.State.DivinePower >= sim.Config.DivinePower.SmiteCost && sim.State.Population > 4 && sim.PendingCommands == 0)
            {
                // The oldest villager who is not one of the First Two.
                var target = sim.State.Villagers.Where(v => v.Id > 2).OrderByDescending(v => v.AgeHours).FirstOrDefault();
                if (target is not null)
                {
                    sim.Enqueue(new SmiteCommand(target.Id));
                }
            }

            sim.Tick();
            peakChaos = Math.Max(peakChaos, sim.State.Chaos);
        }

        Assert.True(peakChaos < 40, $"town was not tidy: peak chaos {peakChaos:F0}");
        sim.Enqueue(new ResetCommand());
        sim.Tick();
        var v = sim.Verdict!;
        Assert.Equal(VerdictOutcome.Lose, v.Outcome);
        Assert.True(sim.State.Log.Count(TownActionKinds.Smite) > 5);

        // What made it a Lose: merciless smiting and wiping out a calm town – not chaos.
        Assert.Equal(-1, Score(v, "mercy"));
        Assert.True(Score(v, "timing") < 0, $"timing {Score(v, "timing"):F2}");
        Assert.Contains(Decisive(v, positive: false), new[] { "mercy", "timing" });
        Assert.Contains(v.Reasons.Take(2), r => r.Contains("smote", StringComparison.Ordinal));
    }

    [Fact]
    public void RunSummary_RoundTripsThroughJson()
    {
        var sim = new Simulation(TestConfig.Default, 13);
        sim.Run(sim.Clock.TicksPerYear * 2);
        sim.Enqueue(new ResetCommand());
        sim.Tick();
        var json = sim.Summary!.ToJson();
        var copy = RunSummary.FromJson(json);
        Assert.Equal(json, copy.ToJson());
        Assert.Equal(sim.Verdict!.Title, copy.Verdict.Title);
    }
}
