using Spg.Core.Commands;
using Spg.Core.Model;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests;

/// <summary>
/// Pacing goals: pressure is felt from the first minutes (chaos above 10 by real minute 5 at 1x) and keeps rising
/// on average toward the spiral, instead of staying flat and spiking late. Measured on real runs over fixed seeds;
/// "chaos during minute N" is the mean of one sample per in-game day within that real minute.
/// </summary>
public sealed class PacingTests
{
    private static readonly long[] Seeds = [1, 2, 3, 4, 5, 6, 7];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Chaos_IsFeltByMinute5_AndClimbsAsTheValleyFills(bool allLaws)
    {
        var perSeed = Seeds.Select(seed => ChaosPerMinute(seed, allLaws, minutes: 20)).ToList();
        double MedianOfMinutes(int from, int to) => Median(perSeed.Select(m => m.Skip(from - 1).Take(to - from + 1).Average()));

        var minute5 = Median(perSeed.Select(m => m[4]));
        Assert.True(minute5 > 10, $"median chaos during minute 5 was {minute5:F1}");

        // Playtest round 4 (D69): pressure comes from land. The founders' crowded house is felt early, the middle
        // is calmer while there are plots to build on, and chaos climbs as the valley fills.
        var early = MedianOfMinutes(5, 9);
        var middle = MedianOfMinutes(10, 14);
        var late = MedianOfMinutes(15, 19);
        Assert.True(late > middle && late > early, $"5-9: {early:F1}, 10-14: {middle:F1}, 15-19: {late:F1}");
    }

    [Fact]
    public void Food_StaysTight_InsteadOfPilingUp()
    {
        var sim = new Simulation(TestConfig.Default, 3);
        var ticksPerMinute = (long)(TestConfig.Default.Targets.TicksPerSecondAt1x * 60);
        var perCapita = new List<double>();
        for (var minute = 0; minute < 18; minute++)
        {
            sim.Run(ticksPerMinute);
            perCapita.Add(sim.State.Food / Math.Max(1, sim.State.Population));
        }

        Assert.True(perCapita.Max() < 25, $"food per villager peaked at {perCapita.Max():F1}");
        Assert.Contains(perCapita, f => f < 4);
    }

    private static double[] ChaosPerMinute(long seed, bool allLaws, int minutes)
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
