using System.Diagnostics;
using Spg.Core;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Serialization;
using Spg.Core.Systems;

namespace Spg.SimRunner;

/// <summary>
/// Are the people a town (docs/design-v0.3.md §B4)? Friends per grown-up at year 30: a line per seed, then all seeds
/// pooled against <c>targets.social*</c> – one town has only about twenty grown-ups then, so the pooled line is the gate.
/// Ends with what the TieSystem and MourningSystem together cost per game day in a full town.
/// </summary>
public static class SocialReport
{
    private const int AtYear = 30;
    private const int TimedPopulation = 500;
    private const int CalmFromPopulation = 400;
    private const double PlentyOfFood = 20_000;
    private const int TimedDays = 200;

    /// <summary>Years run before the stopwatch starts: the JIT needs that long to settle, as it has in any real game.</summary>
    private const int WarmUpYears = 40;

    public static int Run(GameConfig config, RunnerOptions options)
    {
        var t = config.Targets;
        Console.WriteLine($"Social report | seeds {options.Seed}..{options.Seed + options.Seeds - 1} | laws {options.Laws} | year {AtYear} | " +
                          $"target median {t.SocialMedianFriendsMin}-{t.SocialMedianFriendsMax}, loners {t.SocialLonersMin:P0}-{t.SocialLonersMax:P0}, hubs {t.SocialHubsMin:P0}-{t.SocialHubsMax:P0}");
        Console.WriteLine("Seed  | Grown-ups | Median friends | Loners | Hubs | Ties formed+ended in the last year, per grown-up");
        var pooled = new List<int>();
        double churn = 0;
        for (var seed = options.Seed; seed < options.Seed + options.Seeds; seed++)
        {
            var sim = new Simulation(config, seed);
            LawSetup.Apply(sim, options.Laws);
            sim.Run(sim.Clock.TicksPerYear * (AtYear - 1));
            var changes = 0;
            sim.Events.Subscribe<TieFormed>(_ => changes++);
            sim.Events.Subscribe<TieEnded>(_ => changes++);
            sim.Run(sim.Clock.TicksPerYear);
            var friends = sim.State.Villagers.Where(v => v.Stage != LifeStage.Child).Select(v => v.CountTies(TieKind.Friend)).ToList();
            Line($"{seed,5}", friends, changes, config);
            pooled.AddRange(friends);
            churn += changes;
        }

        Line("all  ", pooled, churn, config);
        var median = Median(pooled);
        var loners = Share(pooled, n => n == 0);
        var hubs = Share(pooled, n => n >= config.Ties.AdultMaxFriends);
        var social = Check("median friends", median >= t.SocialMedianFriendsMin && median <= t.SocialMedianFriendsMax)
                     & Check("loners", loners >= t.SocialLonersMin && loners <= t.SocialLonersMax)
                     & Check("hubs", hubs >= t.SocialHubsMin && hubs <= t.SocialHubsMax);
        var fast = Timing(config, options.Seed);
        Console.WriteLine(social && fast ? "SOCIAL ON TARGET" : "SOCIAL OFF TARGET");
        return 0;
    }

    private static void Line(string name, List<int> friends, double changes, GameConfig config) =>
        Console.WriteLine($"{name} | {friends.Count,9} | {Median(friends),14:0.#} | {Share(friends, n => n == 0),6:P0} | {Share(friends, n => n >= config.Ties.AdultMaxFriends),4:P0} | {changes / Math.Max(1, friends.Count):0.00}");

    private static bool Check(string what, bool ok)
    {
        Console.WriteLine($"      {what}: {(ok ? "PASS" : "FAIL")}");
        return ok;
    }

    private static double Median(List<int> values)
    {
        var sorted = values.Order().ToList();
        return sorted.Count == 0 ? 0 : (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2.0;
    }

    private static double Share(List<int> values, Func<int, bool> which) => values.Count == 0 ? 0 : (double)values.Count(which) / values.Count;

    /// <summary>
    /// The first seed's town at its largest (when it is lost), then a calm town of 500 – the gate. Nobody keeps a friend
    /// in a lost town, where a third of the people die each day, so on its own it would make the ties look cheap (D109).
    /// </summary>
    private static bool Timing(GameConfig config, long seed)
    {
        var sim = new Simulation(config, seed);
        var limit = sim.Clock.TicksPerYear * 100;
        string? growing = null;
        while (!sim.State.IsLost && !sim.State.RunEnded && sim.State.Tick < limit)
        {
            sim.Tick();
            if (growing is null && sim.State.Population >= CalmFromPopulation)
            {
                growing = TownStateSerializer.Serialize(sim.State);
            }
        }

        var last = TownStateSerializer.Serialize(sim.State);
        Time(config, last, sim.State.Population, calm: false, $"seed {seed} when lost");
        var ms = Time(config, growing ?? last, TimedPopulation, calm: true, "a calm town, filled up with newcomers");
        return Check($"TieSystem + MourningSystem < {config.Targets.TieSystemMaxMsPerDay} ms per game day at {TimedPopulation} people", ms < config.Targets.TieSystemMaxMsPerDay);
    }

    /// <summary>
    /// Runs the systems by hand, with a stopwatch around the TieSystem and one around the MourningSystem. Everyone who dies is replaced, so the
    /// population stays what the line says; the warm-up also gives the newcomers time to make friends. A calm town has
    /// plenty of food, no chaos, no births and no demands.
    /// </summary>
    private static double Time(GameConfig config, string saved, int people, bool calm, string label)
    {
        var sim = Simulation.Restore(config, TownStateSerializer.Deserialize(saved));
        var ctx = sim.Context;
        var systems = SystemPipeline.CreateDefault()
            .Where(s => !calm || s is not (ChaosSystem or ChaosEventSystem or ReproductionSystem or DemandSystem or EchoSystem)).ToList();
        var warmUp = WarmUpYears * sim.Clock.TicksPerYear;
        var ties = new Stopwatch();
        var mourning = new Stopwatch();
        for (var i = 0; i < warmUp + (TimedDays * sim.Clock.TicksPerDay); i++)
        {
            while (sim.State.Population < people)
            {
                var home = ctx.Random.NextInt(sim.State.Houses.Count);
                ctx.AddVillager(ctx.Factory.CreateFounder(sim.State, i % 2 == 0 ? Sex.Female : Sex.Male, ctx.Clock.YearsToHours(config.Start.AgeYears), sim.State.Houses[home].Id, ctx.Layout.Plaza));
            }

            if (calm)
            {
                sim.State.Food = PlentyOfFood;
            }

            ctx.BeginTick();
            foreach (var system in systems)
            {
                var watch = i < warmUp ? null : system is TieSystem ? ties : system is MourningSystem ? mourning : null;
                watch?.Start();
                system.Update(ctx);
                watch?.Stop();
            }

            sim.State.Tick++;
        }

        var tiesMs = ties.Elapsed.TotalMilliseconds / TimedDays;
        var mourningMs = mourning.Elapsed.TotalMilliseconds / TimedDays;
        Console.WriteLine($"TieSystem {tiesMs:0.000} + MourningSystem {mourningMs:0.000} = {tiesMs + mourningMs:0.000} ms per game day at {sim.State.Population} people, {sim.State.Villagers.Average(v => v.CountTies(TieKind.Friend)):0.0} friends each ({label})");
        return tiesMs + mourningMs;
    }
}
