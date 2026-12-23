using Spg.Core;
using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Model;
using Spg.Core.Serialization;
using Spg.Core.World;

namespace Spg.SimRunner;

/// <summary>
/// Does it matter whom the god smites (docs/design-v0.3.md §B8 #2, D111)? In the same town at the same hour, once the most
/// and once the least connected grown-up is smitten (connected = friends + close family). The cost is the faith the
/// survivors have less than in the same town left alone, a day later – after the tale has been told.
/// </summary>
public static class RippleReport
{
    private const int SmiteHour = 14;

    /// <summary>How many hubs and loners a seed's averages are taken over.</summary>
    private const int Sampled = 3;

    private static readonly int[] AtYears = [30, 45];

    public static int Run(GameConfig config, RunnerOptions options)
    {
        var min = config.Targets.RippleMinRatio;
        Console.WriteLine($"Ripple report | seeds {options.Seed}..{options.Seed + options.Seeds - 1} | laws {options.Laws} | smite at {SmiteHour}:00, faith lost by the town (points per 100 people) a day later | target median ≥ {min}×");
        var onTarget = true;
        foreach (var year in AtYears)
        {
            var rows = new Row[options.Seeds];
            Parallel.For(0, options.Seeds, i => rows[i] = Measure(config, options, options.Seed + i, year));
            Console.WriteLine($"Year {year}: Seed | People | Most connected: ties, cost | Least connected: ties, cost | Ratio | Average hub / loner");
            foreach (var r in rows)
            {
                Console.WriteLine($"         {r.Seed,4} | {r.People,6} | {r.MostTies,20} {r.MostCost * 100,5:0.00} | {r.LeastTies,21} {r.LeastCost * 100,5:0.00} | {r.Ratio,5:0.0} | {r.HubCost * 100,5:0.00} / {r.LonerCost * 100:0.00}");
            }

            var median = Median(rows.Select(r => r.Ratio));
            var ok = median >= min;
            onTarget &= ok;
            Console.WriteLine($"         median {median:0.0}× {(ok ? "PASS" : "FAIL")}; for information: average hub against average loner {Median(rows.Where(r => r.HubCost > 0 && r.LonerCost > 0).Select(r => r.HubCost / r.LonerCost)):0.0}×");
        }

        Console.WriteLine(onTarget ? "RIPPLE ON TARGET" : "RIPPLE OFF TARGET");
        return 0;
    }

    private static Row Measure(GameConfig config, RunnerOptions options, long seed, int year)
    {
        var sim = new Simulation(config, seed);
        LawSetup.Apply(sim, options.Laws);
        sim.Run((year * sim.Clock.TicksPerYear) + (SmiteHour / sim.Clock.HoursPerTick));
        sim.State.DivinePower = config.DivinePower.SmiteCost;
        var saved = TownStateSerializer.Serialize(sim.State);
        var alone = After(config, saved, null);
        var grownUps = sim.State.Villagers.Where(v => v.Stage != LifeStage.Child)
            .Select(v => (v.Id, Friends: v.CountTies(TieKind.Friend), Ties: v.CountTies(TieKind.Friend) + sim.State.Villagers.Count(o => o != v && FamilyRules.AreKin(v, o))))
            .OrderBy(p => p.Ties).ThenBy(p => p.Id).ToList();
        double Cost(int id) => FaithLost(alone, After(config, saved, id));
        double Average(IEnumerable<int> ids) => ids.Take(Sampled).Select(Cost).DefaultIfEmpty(0).Average();
        return new Row(seed, sim.State.Population, grownUps[^1].Ties, Cost(grownUps[^1].Id), grownUps[0].Ties, Cost(grownUps[0].Id),
            Average(grownUps.Where(p => p.Friends >= config.Ties.AdultMaxFriends).Select(p => p.Id)),
            Average(grownUps.Where(p => p.Friends == 0).Select(p => p.Id)));
    }

    /// <summary>Everyone's faith a day later, with or without a smite.</summary>
    private static Dictionary<int, double> After(GameConfig config, string saved, int? smite)
    {
        var sim = Simulation.Restore(config, TownStateSerializer.Deserialize(saved));
        if (smite is { } id)
        {
            sim.Enqueue(new SmiteCommand(id));
        }

        sim.Run(sim.Clock.TicksPerDay);
        return sim.State.Villagers.ToDictionary(v => v.Id, v => v.Traits.Faith);
    }

    /// <summary>Mean faith lost among those alive either way, so the dead one's own faith does not count.</summary>
    private static double FaithLost(Dictionary<int, double> alone, Dictionary<int, double> smitten) =>
        alone.Where(p => smitten.ContainsKey(p.Key)).Average(p => p.Value - smitten[p.Key]);

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        return sorted.Count == 0 ? 0 : (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2;
    }

    private sealed record Row(long Seed, int People, int MostTies, double MostCost, int LeastTies, double LeastCost, double HubCost, double LonerCost)
    {
        /// <summary>Infinite when nobody minds the least connected one's death.</summary>
        public double Ratio => LeastCost <= 1e-9 ? double.PositiveInfinity : MostCost / LeastCost;
    }
}
