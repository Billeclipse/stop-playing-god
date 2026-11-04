using Spg.Core;
using Spg.Core.Config;

namespace Spg.SimRunner;

/// <summary>
/// Pacing report: what a player sees each real minute at 1x. Runs several seeds and prints the median per minute
/// of population, food per villager, hunger, happiness and chaos (plus the chaos range across seeds), so a flat
/// opening or a late spike is obvious at a glance.
/// </summary>
public static class MinuteReport
{
    public static int Run(GameConfig config, RunnerOptions options)
    {
        var minutes = options.Minutes;
        var samples = new List<Sample[]>();
        for (var seed = options.Seed; seed < options.Seed + options.Seeds; seed++)
        {
            samples.Add(Measure(config, seed, options, minutes));
        }

        Console.WriteLine($"Minute report | seeds {options.Seed}..{options.Seed + options.Seeds - 1} | laws {options.Laws} | strategy {options.Strategy} | " +
                          $"1x = {config.Targets.TicksPerSecondAt1x} ticks/s | medians across seeds");
        Console.WriteLine(" Min | Year |  Pop | Food/pop | Hunger | Hungry% | Happy | Broken/min | Chaos | Chaos range");
        for (var m = 0; m < minutes; m++)
        {
            var at = samples.Select(s => s[m]).ToList();
            var chaos = at.Select(s => s.Chaos).ToList();
            Console.WriteLine(
                $"{m + 1,4} | {Median(at.Select(s => s.Year)),4:F1} | {Median(at.Select(s => (double)s.Population)),4:F0} | " +
                $"{Median(at.Select(s => s.FoodPerVillager)),8:F1} | {Median(at.Select(s => s.Hunger)),6:F1} | {Median(at.Select(s => s.HungryShare * 100)),7:F0} | {Median(at.Select(s => s.Happiness)),5:F1} | " +
                $"{Median(at.Select(s => (double)s.LawsBroken)),10:F0} | {Median(chaos),5:F1} | {chaos.Min(),5:F0}-{chaos.Max(),-5:F0}");
        }

        return 0;
    }

    /// <summary>State at the end of each real minute at 1x for one seed (a run that ended repeats its last sample).</summary>
    public static Sample[] Measure(GameConfig config, long seed, RunnerOptions options, int minutes)
    {
        var sim = new Simulation(config, seed);
        LawSetup.Apply(sim, options.Laws);
        var strategy = Strategies.Create(options.Strategy);
        var ticksPerMinute = (long)Math.Round(config.Targets.TicksPerSecondAt1x * 60);
        var result = new Sample[minutes];
        var brokenBefore = 0;
        for (var m = 0; m < minutes; m++)
        {
            for (long t = 0; t < ticksPerMinute && !sim.State.RunEnded; t++)
            {
                strategy(sim);
                sim.Tick();
            }

            var v = sim.State.Villagers;
            result[m] = new Sample(
                sim.State.Tick / (double)sim.Clock.TicksPerYear,
                v.Count,
                v.Count == 0 ? 0 : sim.State.Food / v.Count,
                v.Count == 0 ? 0 : v.Average(x => x.Needs.Hunger),
                v.Count == 0 ? 0 : v.Count(x => x.Needs.Hunger >= HungryLevel) / (double)v.Count,
                v.Count == 0 ? 0 : v.Average(x => x.Needs.Happiness),
                sim.State.Stats.LawsBroken - brokenBefore,
                sim.State.Chaos);
            brokenBefore = sim.State.Stats.LawsBroken;
        }

        return result;
    }

    /// <summary>Hunger at or above which a villager counts as "hungry" in the report.</summary>
    public const double HungryLevel = 60;

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.OrderBy(x => x).ToList();
        return sorted[sorted.Count / 2];
    }

    /// <summary>One sample of the town at a minute boundary.</summary>
    public readonly record struct Sample(double Year, int Population, double FoodPerVillager, double Hunger, double HungryShare, double Happiness, int LawsBroken, double Chaos);
}
