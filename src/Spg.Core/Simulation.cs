using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.Systems;
using Spg.Core.World;

namespace Spg.Core;

/// <summary>
/// The public face of Core: owns one run's state, queues player commands and advances time.
/// Hosts (Godot, SimRunner, tests) only talk to this class – they read <see cref="State"/>, subscribe to
/// <see cref="Events"/> and call <see cref="Enqueue"/> / <see cref="Tick"/>. Everything needed to continue a run
/// lives in <see cref="State"/>, so <see cref="Restore"/> of a saved state continues exactly where it left off.
/// </summary>
public sealed class Simulation
{
    private readonly IReadOnlyList<ISimulationSystem> _systems;

    /// <summary>Starts a new run with the default <see cref="SeededRandom"/> and <see cref="EventBus"/>.</summary>
    public Simulation(GameConfig config, long seed)
        : this(config, new SeededRandom(seed), new EventBus(), seed)
    {
    }

    /// <summary>Starts a new run with injected randomness and event bus.</summary>
    public Simulation(GameConfig config, IRandom random, IEventBus events, long seed)
        : this(config, random, events, NewState(config, random, seed))
    {
    }

    private Simulation(GameConfig config, IRandom random, IEventBus events, TownState state)
    {
        Config = config;
        Random = random;
        Events = events;
        State = state;
        Context = new SimContext(config, State, random, events);
        _systems = SystemPipeline.CreateDefault();
        var verdictConfig = config.Verdict ?? throw new ArgumentException("Config has no verdict section (verdict.json).", nameof(config));
        Judge = new Runs.RunJudge(Context, Judgment.VerdictEvaluator.CreateDefault(verdictConfig),
            verdictConfig.Restraint.InterventionKinds.ToList(), verdictConfig.Restraint.MergedKinds.ToList());
        SaveRandomState();
        if (State.RunEnded)
        {
            Judge.JudgeEndedRun();
        }
    }

    public GameConfig Config { get; }

    public TownState State { get; }

    public IEventBus Events { get; }

    public IRandom Random { get; }

    /// <summary>Shared tick context (clock, layout, census). Read-only use outside Core is fine.</summary>
    public SimContext Context { get; }

    /// <summary>Records the run and produces the Verdict when it ends.</summary>
    public Runs.RunJudge Judge { get; }

    /// <summary>The Verdict, once the run has ended (null during play – by design).</summary>
    public Judgment.Verdict? Verdict => Judge.Verdict;

    public Runs.RunSummary? Summary => Judge.Summary;

    public Time.GameClock Clock => Context.Clock;

    public TownLayout Layout => Context.Layout;

    /// <summary>Why every command but THE RESET is rejected once the town is lost.</summary>
    public const string NoLongerHeard = "They no longer hear you.";

    /// <summary>Why every command but THE RESET is rejected while time stands still (pause = look, not answer).</summary>
    public const string TimeStandsStill = "Time stands still. Let it run to answer.";

    /// <summary>Commands waiting for the next tick.</summary>
    public int PendingCommands => State.PendingCommands.Count;

    /// <summary>
    /// Continues a saved run: <paramref name="state"/> (e.g. from <see cref="Serialization.TownStateSerializer"/>)
    /// carries the RNG state, queued commands and Reset facts, so the continuation is identical to never having
    /// stopped. Pass the same <paramref name="config"/> the run was started with.
    /// </summary>
    public static Simulation Restore(GameConfig config, TownState state, IEventBus? events = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!state.RngStateValid)
        {
            throw new InvalidOperationException(
                "This state was produced with a random generator whose state isn't saved (not IStatefulRandom); resuming it would silently diverge.");
        }

        var random = new SeededRandom(state.Seed) { State = state.RngState };
        return new Simulation(config, random, events ?? new EventBus(), state);
    }

    /// <summary>Queues a player command; it is applied at the start of the next tick.</summary>
    public void Enqueue(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        State.PendingCommands.Add(command);
    }

    /// <summary>
    /// What a host calls instead of <see cref="Enqueue"/> when the god acts while time stands still. Pause is for
    /// looking, not answering (docs/design-v0.2.md §2.4): a command issued while paused is rejected at once with
    /// <see cref="TimeStandsStill"/>, never queued, and leaves no record. THE RESET is the exception: it is queued and the
    /// queue is applied at once, without advancing time.
    /// Commands issued while time ran are not touched: they wait in the queue through the pause and are applied at the
    /// next <see cref="Tick"/>, so an answer clicked just before pausing still counts (QA B04, D98) – or, if THE RESET
    /// comes first, are applied just before it, in the order they were issued. (This reverses D25/D42, where any power
    /// applied while paused; before D98 every queued command was rejected here, including the earlier answer.)
    /// </summary>
    public void IssueWhilePaused(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (State.RunEnded)
        {
            return;
        }

        if (command is not ResetCommand)
        {
            Context.Publish(new CommandRejected(Context.Tick, command.GetType().Name, TimeStandsStill));
            return;
        }

        Enqueue(command);
        Context.BeginTick();
        if (!State.PausedBatchOpen)
        {
            State.CommandBatch++;
            State.PausedBatchOpen = true;
        }

        ApplyQueued();
        if (!State.RunEnded)
        {
            DeathSystem.ResolvePendingDeaths(Context);
            if (State.Villagers.Count == 0)
            {
                Context.EndRun(RunEndReason.Extinction);
            }
        }

        SaveRandomState();
    }

    /// <summary>Advances the simulation by one tick (does nothing once the run has ended).</summary>
    public void Tick()
    {
        if (State.RunEnded)
        {
            return;
        }

        Context.BeginTick();
        State.PausedBatchOpen = false;
        if (State.PendingCommands.Count > 0)
        {
            State.CommandBatch++;
        }

        ApplyQueued();

        if (!State.RunEnded)
        {
            foreach (var system in _systems)
            {
                system.Update(Context);
            }

            if (State.Villagers.Count == 0)
            {
                Context.EndRun(RunEndReason.Extinction);
            }
        }

        State.Tick++;
        SaveRandomState();
    }

    /// <summary>Runs <paramref name="ticks"/> ticks (stops early if the run ends).</summary>
    public void Run(long ticks)
    {
        for (long i = 0; i < ticks && !State.RunEnded; i++)
        {
            Tick();
        }
    }

    private static TownState NewState(GameConfig config, IRandom random, long seed)
    {
        var state = TownSetup.CreateInitialState(config, random, seed);
        state.DivinePower = config.DivinePower.Start;
        return state;
    }

    private void ApplyQueued()
    {
        var queue = State.PendingCommands;
        while (queue.Count > 0 && !State.RunEnded)
        {
            var command = queue[0];
            queue.RemoveAt(0);
            if (State.IsLost && command is not ResetCommand)
            {
                // A lost town no longer hears its god: only THE RESET is left.
                Context.Publish(new CommandRejected(Context.Tick, command.GetType().Name, NoLongerHeard));
                continue;
            }

            command.Apply(Context);
        }
    }

    private void SaveRandomState()
    {
        if (Random is IStatefulRandom stateful)
        {
            State.RngState = stateful.State;
            State.RngStateValid = true;
        }
        else
        {
            State.RngStateValid = false;
        }
    }
}
