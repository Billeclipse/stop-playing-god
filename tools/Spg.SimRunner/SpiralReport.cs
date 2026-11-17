using Spg.Core;
using Spg.Core.Config;

namespace Spg.SimRunner;

/// <summary>
/// Balancing report for plan M6: for many seeds, when does chaos first pass the spiral level, in in-game years and
/// in real minutes at 1x? Prints one line per seed plus median/min/max and whether the median hits the target.
/// </summary>
public static class SpiralReport
{
    public static int Run(GameConfig config, RunnerOptions options)
    {
        var targets = config.Targets;
        Console.WriteLine($"Spiral report | seeds {options.Seed}..{options.Seed + options.Seeds - 1} | laws {options.Laws} | strategy {options.Strategy} | " +
                          $"chaos >= {targets.SpiralChaos} | 1x = {targets.TicksPerSecondAt1x} ticks/s | target {targets.SpiralMinMinutes}-{targets.SpiralMaxMinutes} min");
        Console.WriteLine("Seed | Year | Minutes | Pop at spiral | Peak pop");

        var minutes = new List<double>();
        for (var seed = options.Seed; seed < options.Seed + options.Seeds; seed++)
        {
            var result = Measure(config, seed, options);
            if (result is { } r)
            {
                minutes.Add(r.Minutes);
                Console.WriteLine($"{seed,4} | {r.Year,4:F1} | {r.Minutes,7:F1} | {r.Population,13} | {r.PeakPopulation,8}");
            }
            else
            {
                Console.WriteLine($"{seed,4} |  n/a | never within {options.Years} years");
            }
        }

        if (minutes.Count == 0)
        {
            return 1;
        }

        minutes.Sort();
        var median = minutes[minutes.Count / 2];
        var hit = median >= targets.SpiralMinMinutes && median <= targets.SpiralMaxMinutes;
        var inWindow = minutes.Count(m => m >= targets.SpiralMinMinutes && m <= targets.SpiralMaxMinutes);
        Console.WriteLine($"median {median:F1} min (min {minutes[0]:F1}, max {minutes[^1]:F1}); {inWindow}/{options.Seeds} seeds in window; " +
                          $"spiralled {minutes.Count}/{options.Seeds} -> {(hit ? "ON TARGET" : "OFF TARGET")}");
        return 0;
    }

    /// <summary>Runs one seed until chaos passes the spiral level (or the year limit).</summary>
    public static (double Year, double Minutes, int Population, int PeakPopulation)? Measure(GameConfig config, long seed, RunnerOptions options)
    {
        var sim = new Simulation(config, seed);
        LawSetup.Apply(sim, options.Laws);
        var strategy = Strategies.Create(options.Strategy);
        var limit = sim.Clock.TicksPerYear * options.Years;
        while (sim.State.Tick < limit && !sim.State.RunEnded)
        {
            strategy(sim);
            sim.Tick();
            if (sim.State.Chaos >= config.Targets.SpiralChaos)
            {
                var ticks = sim.State.Tick;
                return (ticks / (double)sim.Clock.TicksPerYear, ticks / config.Targets.TicksPerSecondAt1x / 60.0,
                    sim.State.Population, sim.State.Stats.PeakPopulation);
            }
        }

        return null;
    }
}
