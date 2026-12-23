using Spg.Core;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.SimRunner;

/// <summary>
/// What the cards are about (docs/design-v0.3.md §B6): each kind's share after year 20 and in how many seeds it appears, in
/// towns whose god says nothing. Social cards are the kinds v0.3 adds and trials with an accuser. Report only: the
/// target applies once all of v0.3's kinds are in.
/// </summary>
public static class CardReport
{
    private const int FromYear = 20;
    private const string AccusedTrial = "trial (accused)";

    private static readonly string[] Social = [AccusedTrial, Confession.KindName, Feud.KindName];

    public static int Run(GameConfig config, RunnerOptions options)
    {
        Console.WriteLine($"Card report | seeds {options.Seed}..{options.Seed + options.Seeds - 1} | laws {options.Laws} | year {FromYear} to {options.Years} or until lost");
        var seeds = new List<(string Kind, bool IsFalse)>[options.Seeds];
        Parallel.For(0, options.Seeds, i =>
        {
            var cards = seeds[i] = [];
            var sim = new Simulation(config, options.Seed + i);
            LawSetup.Apply(sim, options.Laws);
            sim.Events.Subscribe<DemandRaised>(e =>
            {
                if (sim.Clock.YearAt(e.Tick) >= FromYear)
                {
                    var trial = sim.State.Demands.Find<Trial>(e.DemandId);
                    cards.Add((trial?.AccuserId is null ? e.Kind : AccusedTrial, trial?.IsFalse == true));
                }
            });
            while (sim.State.Tick < options.Years * sim.Clock.TicksPerYear && !sim.State.IsLost && !sim.State.RunEnded)
            {
                sim.Tick();
            }
        });

        var all = seeds.SelectMany(s => s).ToList();
        Console.WriteLine("Kind            | Cards | Share | Seeds with one");
        foreach (var kind in new[] { Petition.KindName, Strangers.KindName, Trial.KindName }.Concat(Social))
        {
            var count = all.Count(c => c.Kind == kind);
            Console.WriteLine($"{kind,-15} | {count,5} | {count / (double)Math.Max(1, all.Count),5:P0} | {seeds.Count(s => s.Exists(c => c.Kind == kind)),2}/{options.Seeds}");
        }

        var accused = all.Count(c => c.Kind == AccusedTrial);
        Console.WriteLine($"social cards {all.Count(c => Social.Contains(c.Kind)) / (double)Math.Max(1, all.Count):P0} of {all.Count} ({all.Count / (double)options.Seeds:0.0} per seed); " +
                          $"false accusations {all.Count(c => c.IsFalse) / (double)Math.Max(1, accused):P0} of {accused} trials with an accuser");
        return 0;
    }
}
