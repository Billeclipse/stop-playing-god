using Spg.Core.Commands;
using Spg.Core.Model;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests;

/// <summary>
/// Pacing goals (playtest round 4, D70): something happens from the first minutes at 1x – the founders' house fills
/// up and the second house stands within <c>targets.secondHouseMaxMinutes</c> – and chaos climbs as the valley fills
/// toward the 12–19 minute spiral (at 4.55 ticks a second, D115). Measured on real runs over fixed seeds; "chaos during minute N" is the mean of one
/// sample per in-game day within that real minute.
/// </summary>
public sealed class PacingTests
{
    private static readonly long[] Seeds = [1, 2, 3, 4, 5, 6, 7];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Chaos_IsFeltInTheFirstMinutes_AndClimbsAsTheValleyFills(bool allLaws)
    {
        var perSeed = Seeds.Select(seed => ChaosPerMinute(seed, allLaws, minutes: 17)).ToList();
        double MedianOfMinutes(int from, int to) => Median(perSeed.Select(m => m.Skip(from - 1).Take(to - from + 1).Average()));

        // The founders' crowded house is felt early in an untouched town (Rest Day and Worship cheer them up).
        // One seed says little (standard deviation 3.0), so 30 are averaged: over 700 seeds the mean is 8.1, with and
        // without ties (D109).
        if (!allLaws)
        {
            var opening = Enumerable.Range(1, 30).Average(seed => ChaosPerMinute(seed, allLaws, minutes: 5).Max());
            Assert.True(opening > 6, $"mean peak chaos in minutes 1–5 was {opening:F1}");
        }

        var early = MedianOfMinutes(4, 7);
        var middle = MedianOfMinutes(9, 12);
        var late = MedianOfMinutes(13, 17);
        Assert.True(early < middle && middle < late, $"4-7: {early:F1}, 9-12: {middle:F1}, 13-17: {late:F1}");
    }

    [Fact]
    public void TheSecondHouse_StandsEarly()
    {
        var config = TestConfig.Default;
        var ticksPerMinute = config.Targets.TicksPerSecondAt1x * 60;
        var minutes = Seeds.Select(seed =>
        {
            var sim = new Simulation(config, seed);
            while (sim.State.Houses.Count < 2 && sim.State.Tick < ticksPerMinute * 15)
            {
                sim.Tick();
            }

            return sim.State.Tick / ticksPerMinute;
        }).ToList();

        var median = Median(minutes);
        Assert.True(median <= config.Targets.SecondHouseMaxMinutes, $"second house at minute {median:F2} (seeds: {string.Join(", ", minutes.Select(m => m.ToString("F2")))})");
    }

    [Fact]
    public void Food_StaysTight_InsteadOfPilingUp()
    {
        // While the town stands: a lost town empties (and then its stores are nobody's).
        var sim = new Simulation(TestConfig.Default, 3);
        var ticksPerMinute = (long)(TestConfig.Default.Targets.TicksPerSecondAt1x * 60);
        var perCapita = new List<double>();
        for (var minute = 0; minute < 28 && !sim.State.IsLost; minute++)
        {
            sim.Run(ticksPerMinute);
            perCapita.Add(sim.State.Food / Math.Max(1, sim.State.Population));
        }

        Assert.True(perCapita.Count >= 12, $"the town was lost after {perCapita.Count} minutes");

        Assert.True(perCapita.Max() < 25, $"food per villager peaked at {perCapita.Max():F1}");
        Assert.Contains(perCapita, f => f < 4);
    }

    private static double[] ChaosPerMinute(long seed, bool allLaws, int minutes)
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

        var ticksPerMinute = (long)Math.Round(config.Targets.TicksPerSecondAt1x * 60);
        var result = new double[minutes];
        for (var m = 0; m < minutes; m++)
        {
            double sum = 0;
            var samples = 0;
            for (long t = 0; t < ticksPerMinute && !sim.State.RunEnded; t++)
            {
                sim.Tick();
                if (sim.Clock.IsStartOfDay(sim.State.Tick))
                {
                    sum += sim.State.Chaos;
                    samples++;
                }
            }

            result[m] = samples == 0 ? sim.State.Chaos : sum / samples;
        }

        return result;
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.OrderBy(x => x).ToList();
        return sorted[sorted.Count / 2];
    }
}
