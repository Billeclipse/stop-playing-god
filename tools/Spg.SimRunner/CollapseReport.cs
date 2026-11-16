using Spg.Core;
using Spg.Core.Config;
using Spg.Core.Model;

namespace Spg.SimRunner;

/// <summary>
/// Balancing report for the end nobody chose: for many seeds, a god who never resets – when is the town lost, and how
/// many real minutes at 1x later has it torn itself apart? Prints one line per seed plus median/min/max and whether
/// the median hits <c>targets.collapseMinMinutes</c>–<c>collapseMaxMinutes</c>.
/// </summary>
public static class CollapseReport
{
    public static int Run(GameConfig config, RunnerOptions options)
    {
        var targets = config.Targets;
        Console.WriteLine($"Collapse report | seeds {options.Seed}..{options.Seed + options.Seeds - 1} | laws {options.Laws} | strategy {options.Strategy} | " +
                          $"1x = {targets.TicksPerSecondAt1x} ticks/s | target {targets.CollapseMinMinutes}-{targets.CollapseMaxMinutes} min from lost to the end");
        Console.WriteLine("Seed | Lost at min | Pop when lost | Half gone after | Gone after | Births after | Ended by");

        var minutes = new List<double>();
        for (var seed = options.Seed; seed < options.Seed + options.Seeds; seed++)
        {
            var r = Measure(config, seed, options);
            if (r.MinutesToEnd is { } gone)
            {
                minutes.Add(gone);
                Console.WriteLine($"{seed,4} | {r.LostAtMinute,11:F1} | {r.PopulationWhenLost,13} | {r.MinutesToHalf,11:F1} min | {gone,6:F1} min | {r.BirthsAfterLost,12} | {r.EndReason}");
            }
            else
            {
                Console.WriteLine($"{seed,4} | {(r.LostAtMinute is { } lost ? lost.ToString("F1") : "never"),11} | still standing after {options.Years} years");
            }
        }

        if (minutes.Count == 0)
        {
            return 1;
        }

        minutes.Sort();
        var median = minutes[minutes.Count / 2];
        var hit = minutes.Count == options.Seeds && median >= targets.CollapseMinMinutes && median <= targets.CollapseMaxMinutes;
        var inWindow = minutes.Count(m => m >= targets.CollapseMinMinutes && m <= targets.CollapseMaxMinutes);
        Console.WriteLine($"median {median:F1} min (min {minutes[0]:F1}, max {minutes[^1]:F1}); {inWindow}/{options.Seeds} seeds in window; " +
                          $"ended by themselves {minutes.Count}/{options.Seeds} -> {(hit ? "ON TARGET" : "OFF TARGET")}");
        return 0;
    }

    /// <summary>What one never-reset run did after its town was lost (minutes are real minutes at 1x).</summary>
    public readonly record struct Result(double? LostAtMinute, int PopulationWhenLost, double MinutesToHalf, double? MinutesToEnd, int BirthsAfterLost, RunEndReason? EndReason);

    /// <summary>Runs one seed, never resetting, until the run ends by itself (or the year limit).</summary>
    public static Result Measure(GameConfig config, long seed, RunnerOptions options)
    {
        var sim = new Simulation(config, seed);
        LawSetup.Apply(sim, options.Laws);
        var strategy = Strategies.Create(options.Strategy);
        var ticksPerMinute = config.Targets.TicksPerSecondAt1x * 60;
        var limit = sim.Clock.TicksPerYear * options.Years;
        long? lostTick = null;
        long? halfTick = null;
        var populationWhenLost = 0;
        var birthsWhenLost = 0;
        while (sim.State.Tick < limit && !sim.State.RunEnded)
        {
            strategy(sim);
            sim.Tick();
            if (lostTick is null && sim.State.IsLost)
            {
                lostTick = sim.State.Tick;
                populationWhenLost = sim.State.Population;
                birthsWhenLost = sim.State.Stats.Births;
            }

            if (lostTick is not null && halfTick is null && sim.State.Population * 2 <= populationWhenLost)
            {
                halfTick = sim.State.Tick;
            }
        }

        if (lostTick is not { } lost)
        {
            return new Result(null, 0, 0, null, 0, sim.State.EndReason);
        }

        return new Result(
            lost / ticksPerMinute,
            populationWhenLost,
            ((halfTick ?? sim.State.Tick) - lost) / ticksPerMinute,
            sim.State.RunEnded ? (sim.State.Tick - lost) / ticksPerMinute : null,
            sim.State.Stats.Births - birthsWhenLost,
            sim.State.EndReason);
    }
}
