using Spg.Core;
using Spg.Core.Commands;
using Spg.Core.Model;

namespace Spg.SimRunner;

/// <summary>
/// Scripted "players" for balancing the Verdict: each is called before every tick and may enqueue commands.
/// </summary>
public static class Strategies
{
    public static Action<Simulation> Create(string name) => name.ToLowerInvariant() switch
    {
        "none" => _ => { },
        "smite" => Smiter,
        "meddle" => Meddler,
        _ => throw new ArgumentException($"Unknown strategy '{name}' (none, smite, meddle)."),
    };

    /// <summary>Smites someone whenever power allows – rule-breakers first, otherwise anyone.</summary>
    private static void Smiter(Simulation sim)
    {
        if (sim.State.DivinePower < sim.Config.DivinePower.SmiteCost || sim.State.Villagers.Count < 3 || sim.PendingCommands > 0)
        {
            return;
        }

        var target = sim.State.Villagers
            .Where(v => v.Stage != LifeStage.Child)
            .OrderByDescending(v => v.LastLawBrokenTick ?? -1)
            .FirstOrDefault();
        if (target is not null)
        {
            sim.Enqueue(new SmiteCommand(target.Id));
        }
    }

    /// <summary>Blesses and inspires whenever possible and flips a law every in-game year.</summary>
    private static void Meddler(Simulation sim)
    {
        if (sim.PendingCommands > 0)
        {
            return;
        }

        var cfg = sim.Config.DivinePower;
        if (sim.State.DivinePower >= cfg.InspireCost + cfg.BlessCost)
        {
            sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
            sim.Enqueue(new InspireCommand(sim.Layout.Plaza));
        }

        if (sim.Clock.IsStartOfYear(sim.State.Tick) && sim.State.Tick > 0)
        {
            var laws = sim.Config.Laws.Definitions;
            var law = laws[(int)(sim.Clock.YearAt(sim.State.Tick) % laws.Count)].Id;
            sim.Enqueue(new SetLawCommand(law, !sim.State.IsLawActive(law)));
        }
    }
}
