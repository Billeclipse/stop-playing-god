using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.World;

namespace Spg.Core;

/// <summary>
/// The public face of Core: owns one run's state, queues player commands and advances time.
/// Hosts (Godot, SimRunner, tests) only talk to this class – they read <see cref="State"/>, subscribe to
/// <see cref="Events"/> and call <see cref="Enqueue"/> / <see cref="Tick"/>.
/// </summary>
public sealed class Simulation
{
    private readonly Queue<ICommand> _pending = new();
    private readonly IReadOnlyList<ISimulationSystem> _systems;

    /// <summary>Starts a new run with the default <see cref="SeededRandom"/> and <see cref="EventBus"/>.</summary>
    public Simulation(GameConfig config, long seed)
        : this(config, new SeededRandom(seed), new EventBus(), seed)
    {
    }

    /// <summary>Starts a new run with injected randomness and event bus.</summary>
    public Simulation(GameConfig config, IRandom random, IEventBus events, long seed)
    {
        Config = config;
        Random = random;
        Events = events;
        State = TownSetup.CreateInitialState(config, random, seed);
        Context = new SimContext(config, State, random, events);
        _systems = SystemPipeline.CreateDefault();
    }

    public GameConfig Config { get; }

    public TownState State { get; }

    public IEventBus Events { get; }

    public IRandom Random { get; }

    /// <summary>Shared tick context (clock, layout, census). Read-only use outside Core is fine.</summary>
    public SimContext Context { get; }

    public Time.GameClock Clock => Context.Clock;

    public TownLayout Layout => Context.Layout;

    /// <summary>Commands waiting for the next tick.</summary>
    public int PendingCommands => _pending.Count;

    /// <summary>Queues a player command; it is applied at the start of the next tick.</summary>
    public void Enqueue(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _pending.Enqueue(command);
    }

    /// <summary>Advances the simulation by one tick (does nothing once the run has ended).</summary>
    public void Tick()
    {
        if (State.RunEnded)
        {
            return;
        }

        Context.BeginTick();
        while (_pending.Count > 0 && !State.RunEnded)
        {
            _pending.Dequeue().Apply(Context);
        }

        if (!State.RunEnded)
        {
            foreach (var system in _systems)
            {
                system.Update(Context);
            }

            if (State.Villagers.Count == 0)
            {
                EndRun(RunEndReason.Extinction);
            }
        }

        State.Tick++;
    }

    /// <summary>Runs <paramref name="ticks"/> ticks (stops early if the run ends).</summary>
    public void Run(long ticks)
    {
        for (long i = 0; i < ticks && !State.RunEnded; i++)
        {
            Tick();
        }
    }

    private void EndRun(RunEndReason reason)
    {
        State.RunEnded = true;
        Events.Publish(new RunEnded(State.Tick, reason));
    }
}
