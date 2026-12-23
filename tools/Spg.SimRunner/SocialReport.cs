using System.Diagnostics;
using Spg.Core;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Serialization;
using Spg.Core.Systems;
using Spg.Core.World;

namespace Spg.SimRunner;

/// <summary>
/// Are the people a town (docs/design-v0.3.md §B4)? Friends per grown-up at year 30: a line per seed, then all seeds
/// pooled against <c>targets.social*</c> – one town has only about twenty grown-ups then, so the pooled line is the gate.
/// Then grudges, feuds, quarrels and fights, and what everything v0.3 adds costs per game day in a full town.
/// </summary>
public static class SocialReport
{
    private const int AtYear = 30;

    /// <summary>Grudges need thieves, feuds need grudges, fights need chaos: also looked at later, up to the usual spiral.</summary>
    private static readonly int[] GrudgeYears = [AtYear, 45, 60];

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
        Console.WriteLine("Seed  | Grown-ups | Median friends | Loners | Hubs | Friendships formed+ended in the last year, per grown-up");
        var pooled = new List<int>();
        double churn = 0;
        var towns = new Town[options.Seeds];
        Parallel.For(0, options.Seeds, i => towns[i] = Grow(config, options, options.Seed + i));
        for (var i = 0; i < towns.Length; i++)
        {
            Line($"{options.Seed + i,5}", towns[i].Friends, towns[i].Changes, config);
            pooled.AddRange(towns[i].Friends);
            churn += towns[i].Changes;
        }

        Line("all  ", pooled, churn, config);
        var median = Median(pooled);
        var loners = Share(pooled, n => n == 0);
        var hubs = Share(pooled, n => n >= config.Ties.AdultMaxFriends);
        var social = Check("median friends", median >= t.SocialMedianFriendsMin && median <= t.SocialMedianFriendsMax)
                     & Check("loners", loners >= t.SocialLonersMin && loners <= t.SocialLonersMax)
                     & Check("hubs", hubs >= t.SocialHubsMin && hubs <= t.SocialHubsMax);
        Console.WriteLine("Year  | Grown-ups | Grudges per grown-up | Feuds per town | Quarrels | Fights | Feuds begun (a year, per town)");
        for (var k = 0; k < GrudgeYears.Length; k++)
        {
            var at = towns.Select(town => town.Anger[k]).ToList();
            Console.WriteLine($"{GrudgeYears[k],5} | {at.Average(a => a.GrownUps),9:0} | {at.Sum(a => a.Grudges) / (double)Math.Max(1, at.Sum(a => a.GrownUps)),20:0.00} | {at.Average(a => a.Feuds),14:0.0} | {at.Average(a => a.Quarrels),8:0.0} | {at.Average(a => a.Fights),6:0.0} | {at.Average(a => a.Begun):0.0}");
        }

        var (meals, prevented, thefts) = (towns.Sum(x => x.Meals), towns.Sum(x => x.Prevented), towns.Sum(x => x.Thefts));
        var share = prevented / (double)Math.Max(1, prevented + thefts);
        Console.WriteLine($"to year {GrudgeYears[^1]}: {meals / (double)towns.Length:0.0} meals shared, {towns.Average(x => x.Stirred):0.0} friends stirred, {towns.Average(x => x.CliqueRiots):0.0} riots begun by a clique, {towns.Average(x => x.Prophets):0.0} prophets per town; {prevented} of {prevented + thefts} thefts prevented ({share:P1})");
        social &= Check("thefts prevented", share <= t.CharityMaxTheftsPrevented);

        var fast = Timing(config, options);
        Console.WriteLine(social && fast ? "SOCIAL ON TARGET" : "SOCIAL OFF TARGET");
        return 0;
    }

    /// <summary>One seed: friends at the gate's year, and what grudges do in the year before each of <see cref="GrudgeYears"/>.</summary>
    private static Town Grow(GameConfig config, RunnerOptions options, long seed)
    {
        var sim = new Simulation(config, seed);
        LawSetup.Apply(sim, options.Laws);
        var (changes, quarrels, fights, begun) = (0, 0, 0, 0);
        sim.Events.Subscribe<TieFormed>(e => changes += e.Kind == TieKind.Friend ? 1 : 0);
        sim.Events.Subscribe<TieEnded>(e => changes += e.Kind == TieKind.Friend ? 1 : 0);
        sim.Events.Subscribe<Quarrelled>(e => (quarrels, fights) = e.Fight ? (quarrels, fights + 1) : (quarrels + 1, fights));
        sim.Events.Subscribe<FeudBegan>(_ => begun++);
        var (meals, prevented, thefts, stirred, riots, prophets) = (0, 0, 0, 0, 0, 0);
        sim.Events.Subscribe<MealGiven>(e => (meals, prevented) = (meals + 1, prevented + (e.PreventedTheft ? 1 : 0)));
        sim.Events.Subscribe<DefianceStirred>(_ => stirred++);
        sim.Events.Subscribe<RiotBroke>(e => riots += e.LeaderId is null ? 0 : 1);
        sim.Events.Subscribe<ProphetRose>(_ => prophets++);
        List<int> friends = [];
        var friendChanges = 0;
        var anger = new List<Anger>();
        foreach (var year in GrudgeYears)
        {
            Run((sim.Clock.TicksPerYear * (year - 1)) - sim.State.Tick);
            (changes, quarrels, fights, begun) = (0, 0, 0, 0);
            Run(sim.Clock.TicksPerYear);
            var grownUps = sim.State.Villagers.Where(v => v.Stage != LifeStage.Child).ToList();
            anger.Add(new Anger(grownUps.Count, grownUps.Sum(v => v.CountTies(TieKind.Grudge)), FeudRules.All(sim.Context).Count, quarrels, fights, begun));
            if (year == AtYear)
            {
                friends = grownUps.Select(v => v.CountTies(TieKind.Friend)).ToList();
                friendChanges = changes;
            }
        }

        return new Town(friends, friendChanges, anger, meals, prevented, thefts, stirred, riots, prophets);

        void Run(long ticks)
        {
            for (var i = 0L; i < ticks; i++)
            {
                sim.Tick();
                thefts += sim.State.Villagers.Count(v => v.Activity == Spg.Core.Model.Activity.StealFood);
            }
        }
    }

    private sealed record Town(List<int> Friends, int Changes, List<Anger> Anger, int Meals, int Prevented, int Thefts, int Stirred, int CliqueRiots, int Prophets);

    private sealed record Anger(int GrownUps, int Grudges, int Feuds, int Quarrels, int Fights, int Begun);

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
    private static bool Timing(GameConfig config, RunnerOptions options)
    {
        var sim = new Simulation(config, options.Seed);
        LawSetup.Apply(sim, options.Laws);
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
        Time(config, last, sim.State.Population, calm: false, $"seed {options.Seed} when lost");
        var ms = Time(config, growing ?? last, TimedPopulation, calm: true, "a calm town, filled up with newcomers");
        return Check($"all v0.3 systems ≤ {config.Targets.SocialMaxMsPerDay} ms per game day at {TimedPopulation} people", ms <= config.Targets.SocialMaxMsPerDay);
    }

    /// <summary>
    /// Runs the systems by hand, with a stopwatch around each one v0.3 added – and around all of DeathSystem, a little more
    /// than what it spends on mourners and ties (its own old-age rolls count too). Everyone who dies is replaced, so the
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
        var watches = systems.Where(s => s is TieSystem or MourningSystem or FeelingSystem or TaleSystem or QuarrelSystem or DeathSystem
            or CharitySystem or InfluenceSystem or RingleaderSystem or ProphetSystem).ToDictionary(s => s, _ => new Stopwatch());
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
                sim.State.Chaos = 0; // the town it was filled up from may have been a restless one
            }

            ctx.BeginTick();
            foreach (var system in systems)
            {
                var watch = i < warmUp ? null : watches.GetValueOrDefault(system);
                watch?.Start();
                system.Update(ctx);
                watch?.Stop();
            }

            sim.State.Tick++;
        }

        var total = watches.Values.Sum(w => w.Elapsed.TotalMilliseconds) / TimedDays;
        Console.WriteLine(string.Join(" + ", watches.Select(w => $"{w.Key.GetType().Name} {w.Value.Elapsed.TotalMilliseconds / TimedDays:0.000}")) +
                          $" = {total:0.000} ms per game day at {sim.State.Population} people, {sim.State.Villagers.Average(v => v.CountTies(TieKind.Friend)):0.0} friends and {sim.State.Villagers.Average(v => v.CountTies(TieKind.Grudge)):0.00} grudges each ({label})");
        return total;
    }
}
