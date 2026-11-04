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
    /// Pillar 1: an untouched town that was lost must not calm down again – not when births stop (at the population
    /// cap, or because every home is too crowded for more children) and houses and food catch up.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void UntouchedTown_StaysSpiralled_OnceLost(long seed)
    {
        var config = TestConfig.Default;
        var sim = new Simulation(config, seed);
        var ticksPerMinute = (long)(config.Targets.TicksPerSecondAt1x * 60);
        var lowestAfterLost = 100.0;
        for (var minute = 0; minute < 40; minute++)
        {
            for (long t = 0; t < ticksPerMinute; t++)
            {
                sim.Tick();
                if (sim.State.FirstLostTick is not null)
                {
                    lowestAfterLost = Math.Min(lowestAfterLost, sim.State.Chaos);
                }
            }
        }

        Assert.NotNull(sim.State.FirstLostTick);
        Assert.True(lowestAfterLost >= config.Targets.SpiralChaos - 15, $"chaos fell back to {lowestAfterLost:F0} after the town was lost");
        Assert.True(sim.State.Chaos >= config.Targets.SpiralChaos, $"chaos at minute 40: {sim.State.Chaos:F0}");
    }

    /// <summary>
    /// Review item B: unrest is capped below the recovery level, so a lost town is not lost for good. A god who
    /// blesses whenever possible (each blessing relieves unrest) keeps unrest down and can bring a lost town back –
    /// not every town, since crowding alone can hold chaos at the top – while the same towns left alone stay lost.
    /// </summary>
    [Fact]
    public void LostTowns_CanRecoverWithHeavyBlessing_WhileTheUntouchedCopiesStayLost()
    {
        var recovered = new List<long>();
        foreach (var seed in new long[] { 1, 2, 3, 4, 5, 6 })
        {
            var (blessedRecovered, untouchedRecovered, blessedUnrest, untouchedUnrest) = BlessAfterTheFall(seed);
            Assert.False(untouchedRecovered, $"seed {seed}: the untouched town recovered on its own");
            Assert.True(blessedUnrest < untouchedUnrest, $"seed {seed}: blessing did not keep unrest down ({blessedUnrest:F0} vs {untouchedUnrest:F0})");
            if (blessedRecovered)
            {
                recovered.Add(seed);
            }
        }

        Assert.NotEmpty(recovered);
    }

    private static (bool BlessedRecovered, bool UntouchedRecovered, double BlessedUnrest, double UntouchedUnrest) BlessAfterTheFall(long seed)
    {
        var config = TestConfig.Default;
        var origin = new Simulation(config, seed);
        var limit = origin.Clock.TicksPerYear * 80;
        while (!origin.State.IsLost && origin.State.Tick < limit)
        {
            origin.Tick();
        }

        Assert.True(origin.State.IsLost, $"seed {seed} never got lost");
        var saved = Serialization.TownStateSerializer.Serialize(origin.State);
        var untouched = Simulation.Restore(config, Serialization.TownStateSerializer.Deserialize(saved));
        var blessed = Simulation.Restore(config, Serialization.TownStateSerializer.Deserialize(saved));

        var untouchedRecovered = false;
        var blessedRecovered = false;
        for (long t = 0; t < origin.Clock.TicksPerYear * 25 && !blessedRecovered; t++)
        {
            if (blessed.State.DivinePower >= config.DivinePower.BlessCost)
            {
                blessed.Enqueue(new BlessCommand(blessed.Layout.Plaza));
            }

            blessed.Tick();
            untouched.Tick();
            blessedRecovered = !blessed.State.IsLost;
            untouchedRecovered |= !untouched.State.IsLost;
        }

        return (blessedRecovered, untouchedRecovered, blessed.State.Unrest, untouched.State.Unrest);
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
