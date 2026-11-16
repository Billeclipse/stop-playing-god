using Spg.Core.Commands;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Model;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests;

/// <summary>
/// Plan M6 balance goals, checked on real runs so a JSON tweak can't silently break them:
/// a typical town spirals (chaos ≥ targets.spiralChaos) within the target window of real minutes at 1x,
/// and the god has something to spend early on.
/// </summary>
public sealed class BalanceTests
{
    private static readonly long[] Seeds = [1, 2, 3, 4, 5];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TypicalRun_SpiralsWithinTargetMinutesAt1x(bool allLaws)
    {
        var targets = TestConfig.Default.Targets;
        var minutes = Seeds.Select(seed => MinutesToSpiral(seed, allLaws)).OrderBy(m => m).ToList();
        var median = minutes[minutes.Count / 2];
        Assert.True(
            median >= targets.SpiralMinMinutes && median <= targets.SpiralMaxMinutes,
            $"median {median:F1} min, runs: {string.Join(", ", minutes.Select(m => m.ToString("F1")))}");
    }

    /// <summary>
    /// Pillar 1, to its end: an untouched town that was lost never calms down again – and if the god will not end it,
    /// it ends by itself: nobody is born, the riots get deadlier, and within targets.collapseMinMinutes–MaxMinutes
    /// nobody is left. The Verdict then says the end was not chosen. (It used to sit at the population cap forever.)
    /// </summary>
    [Fact]
    public void ALostTown_LeftAlone_TearsItselfApart_WithinTheCollapseWindow_AndTheVerdictSaysNotChosen()
    {
        var config = TestConfig.Default;
        var targets = config.Targets;
        var ticksPerMinute = targets.TicksPerSecondAt1x * 60;
        var minutes = new List<double>();
        foreach (var seed in Seeds)
        {
            var sim = new Simulation(config, seed);
            var birthsAfterLost = 0;
            var arrivalsAfterLost = 0;
            sim.Events.Subscribe<VillagerBorn>(_ => birthsAfterLost += sim.State.IsLost ? 1 : 0);
            sim.Events.Subscribe<VillagerArrived>(_ => arrivalsAfterLost += sim.State.IsLost ? 1 : 0);
            var lowestAfterLost = 100.0;
            var limit = sim.Clock.TicksPerYear * 100;
            while (!sim.State.RunEnded && sim.State.Tick < limit)
            {
                sim.Tick();
                if (sim.State.IsLost && !sim.State.RunEnded)
                {
                    lowestAfterLost = Math.Min(lowestAfterLost, sim.State.Chaos);
                }
            }

            Assert.True(sim.State.RunEnded, $"seed {seed}: still {sim.State.Population} people after 100 years");
            Assert.Equal(RunEndReason.Extinction, sim.State.EndReason);
            Assert.Equal(0, sim.State.Population);
            Assert.Equal(0, birthsAfterLost);
            Assert.Equal(0, arrivalsAfterLost);
            Assert.True(lowestAfterLost >= config.Chaos.LostLevel, $"seed {seed}: chaos fell back to {lowestAfterLost:F0} after the town was lost");

            var gone = (sim.State.Tick - sim.State.FirstLostTick!.Value) / ticksPerMinute;
            Assert.True(gone >= targets.CollapseMinMinutes - 0.5 && gone <= targets.CollapseMaxMinutes + 0.5, $"seed {seed}: gone {gone:F1} min after it was lost");
            minutes.Add(gone);

            var verdict = sim.Verdict!;
            var timing = verdict.Criteria.Single(c => c.CriterionId == "timing");
            Assert.Equal(config.Verdict!.Timing.NotChosenText, timing.Reasons[0]);
            Assert.Equal(-1, timing.Score);
            Assert.Equal(VerdictOutcome.Lose, verdict.Outcome);
        }

        minutes.Sort();
        var median = minutes[minutes.Count / 2];
        Assert.True(
            median >= targets.CollapseMinMinutes && median <= targets.CollapseMaxMinutes,
            $"median {median:F1} min from lost to the end, runs: {string.Join(", ", minutes.Select(m => m.ToString("F1")))}");
    }

    [Fact]
    public void TheResetStillEndsALostTown_BeforeItEndsItself()
    {
        var sim = new Simulation(TestConfig.Default, 1);
        var limit = sim.Clock.TicksPerYear * 100;
        while (!sim.State.IsLost && sim.State.Tick < limit)
        {
            sim.Tick();
        }

        Assert.True(sim.State.IsLost);
        sim.Run(sim.Clock.TicksPerYear * 3);
        Assert.False(sim.State.RunEnded);
        var alive = sim.State.Population;
        Assert.True(alive > 0);

        sim.Enqueue(new ResetCommand());
        sim.Tick();
        Assert.Equal(RunEndReason.Reset, sim.State.EndReason);
        Assert.Equal(alive, sim.State.Reset!.PopulationWiped);
        var timing = sim.Verdict!.Criteria.Single(c => c.CriterionId == "timing");
        Assert.NotEqual(TestConfig.Default.Verdict!.Timing.NotChosenText, timing.Reasons[0]);
        Assert.True(timing.Score > -1, $"a Reset three years after the fall scored {timing.Score:F2}");
    }

    [Fact]
    public void FirstYear_GivesEnoughDivinePowerForSeveralActs()
    {
        var config = TestConfig.Default with { DivinePower = TestConfig.Default.DivinePower with { Start = 0 } };
        var sim = new Simulation(config, 42);
        sim.Run(sim.Clock.TicksPerYear);
        Assert.True(
            sim.State.DivinePower >= 3 * config.DivinePower.BlessCost,
            $"only {sim.State.DivinePower:F0} power after one year");
    }

    private static double MinutesToSpiral(long seed, bool allLaws)
    {
        var config = TestConfig.Default;
        var sim = new Simulation(config, seed);
        if (allLaws)
        {
            foreach (var law in config.Laws.Definitions)
            {
                sim.Enqueue(new SetLawCommand(law.Id, true));
            }
        }

        var limit = sim.Clock.TicksPerYear * 80;
        while (sim.State.Chaos < config.Targets.SpiralChaos && sim.State.Tick < limit && !sim.State.RunEnded)
        {
            sim.Tick();
        }

        return sim.State.Tick / config.Targets.TicksPerSecondAt1x / 60.0;
    }
}
