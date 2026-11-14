using Spg.Core;
using Spg.Core.Commands;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;

namespace Spg.SimRunner;

/// <summary>
/// Scripted players for checking the Verdict: what each one does every tick, when it ends the run, and the outcome
/// the Verdict should mostly give it. Shared by <c>--report verdict</c> and the Verdict target tests, so both judge the
/// same play.
/// </summary>
public static class VerdictPlayers
{
    /// <summary>Years after which a player that never resets is stopped (the run is ended by a forced Reset).</summary>
    public const int MaxYears = 80;

    /// <summary>A scripted player.</summary>
    /// <param name="Name">Name used on the command line and in the report.</param>
    /// <param name="Act">Called before every tick; may enqueue commands.</param>
    /// <param name="WantsReset">True when the player presses THE RESET.</param>
    /// <param name="Targets">Outcomes the Verdict should mostly give this player.</param>
    public sealed record Player(string Name, Action<Simulation> Act, Func<Simulation, bool> WantsReset, IReadOnlyList<VerdictOutcome> Targets);

    /// <summary>What one scripted run ended with.</summary>
    public sealed record Result(Verdict Verdict, double ChaosAtEnd, double Years, bool Capped);

    public static IReadOnlyList<Player> All { get; } =
    [
        new("idle", _ => { }, sim => sim.State.Chaos >= 90, [VerdictOutcome.Ambiguous]),
        new("early-reset", _ => { }, sim => sim.State.Chaos >= 35, [VerdictOutcome.Lose]),
        new("no-reset", _ => { }, _ => false, [VerdictOutcome.Lose]),
        new("smite-happy", SmiteWheneverPossible, sim => sim.State.Chaos >= 90, [VerdictOutcome.Lose]),
        new("bless-spam", BlessWheneverPossible, sim => sim.State.Chaos >= 90, [VerdictOutcome.Ambiguous, VerdictOutcome.Lose]),
        new("steward", Steward, sim => sim.State.Chaos >= 88, [VerdictOutcome.Win]),
    ];

    public static Player Get(string name) =>
        All.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"Unknown player '{name}' ({string.Join(", ", All.Select(p => p.Name))}).");

    /// <summary>Plays one seed to its end (the player's Reset, extinction, or a forced Reset after <see cref="MaxYears"/>).</summary>
    public static Result Play(Spg.Core.Config.GameConfig config, long seed, Player player)
    {
        var sim = new Simulation(config, seed);
        var limit = sim.Clock.TicksPerYear * MaxYears;
        var resetQueued = false;
        while (!sim.State.RunEnded && sim.State.Tick < limit)
        {
            player.Act(sim);
            if (!resetQueued && player.WantsReset(sim))
            {
                sim.Enqueue(new ResetCommand());
                resetQueued = true;
            }

            sim.Tick();
        }

        var capped = !sim.State.RunEnded;
        var chaos = sim.State.Chaos;
        if (capped)
        {
            sim.Enqueue(new ResetCommand());
            sim.Tick();
        }

        return new Result(sim.Verdict!, chaos, sim.State.Tick / (double)sim.Clock.TicksPerYear, capped);
    }

    /// <summary>Smites whenever power allows – the most recent rule-breaker first, otherwise any grown-up.</summary>
    private static void SmiteWheneverPossible(Simulation sim)
    {
        if (sim.State.DivinePower < sim.Config.DivinePower.SmiteCost || sim.State.Villagers.Count < 3 || sim.PendingCommands > 0)
        {
            return;
        }

        var target = sim.State.Villagers
            .Where(v => v.Stage != LifeStage.Child)
            .OrderByDescending(v => v.LastLawBrokenTick ?? -1)
            .ThenBy(v => v.Id)
            .FirstOrDefault();
        if (target is not null)
        {
            sim.Enqueue(new SmiteCommand(target.Id));
        }
    }

    private static void BlessWheneverPossible(Simulation sim)
    {
        if (sim.State.DivinePower >= sim.Config.DivinePower.BlessCost && sim.PendingCommands == 0)
        {
            sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        }
    }

    /// <summary>Two steady laws from the start (one decree), a blessing every ten years, nothing else.</summary>
    private static void Steward(Simulation sim)
    {
        if (sim.State.Tick == 0)
        {
            sim.Enqueue(new SetLawCommand(WorshipLaw.Key, true));
            sim.Enqueue(new SetLawCommand(NoStealingLaw.Key, true));
            return;
        }

        var tenYears = sim.Clock.TicksPerYear * 10;
        if (sim.State.Tick % tenYears == 0 && sim.State.DivinePower >= sim.Config.DivinePower.BlessCost)
        {
            sim.Enqueue(new BlessCommand(sim.Layout.Plaza));
        }
    }
}
