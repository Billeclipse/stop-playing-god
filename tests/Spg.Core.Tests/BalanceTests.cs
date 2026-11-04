using Spg.Core.Commands;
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
    /// Pillar 1: an untouched town that spiralled must not calm down again – not even at the population cap,
    /// where births stop and houses and food catch up.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void UntouchedTown_StaysSpiralled_EvenAtThePopulationCap(long seed)
    {
        var config = TestConfig.Default;
        var sim = new Simulation(config, seed);
        var ticksPerMinute = (long)(config.Targets.TicksPerSecondAt1x * 60);
        var spiralled = false;
        var lowestAfter = 100.0;
        for (var minute = 0; minute < 40; minute++)
        {
            for (long t = 0; t < ticksPerMinute; t++)
            {
                sim.Tick();
                spiralled |= sim.State.Chaos >= config.Targets.SpiralChaos;
                if (spiralled)
                {
                    lowestAfter = Math.Min(lowestAfter, sim.State.Chaos);
                }
            }
        }

        Assert.True(spiralled, "never spiralled");
        Assert.True(sim.State.Population >= config.Reproduction.PopulationCap * 0.9, $"population {sim.State.Population}");
        Assert.True(lowestAfter >= 60, $"chaos fell back to {lowestAfter:F0} after the spiral");
        Assert.True(sim.State.Chaos >= config.Targets.SpiralChaos, $"chaos at minute 40: {sim.State.Chaos:F0}");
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
            foreach (var law in Enum.GetValues<LawId>())
            {
                sim.Enqueue(new SetLawCommand(law, true));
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
