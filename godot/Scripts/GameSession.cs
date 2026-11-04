using Spg.Core;
using Spg.Core.Config;
using Spg.Core.Events;

namespace StopPlayingGod;

/// <summary>
/// One run as seen from Godot: the Core <see cref="Simulation"/> plus the event subscriptions the presentation
/// made on it. Disposing it drops every subscription, so starting a new world never leaks handlers.
/// </summary>
public sealed class GameSession : IDisposable
{
    private readonly List<IDisposable> _subscriptions = new();

    public GameSession(GameConfig config, long seed)
    {
        Seed = seed;

        // A broken visual handler must never break the simulation: report it and keep going.
        var bus = new EventBus((ex, e) => Godot.GD.PushError($"Event handler for {e.GetType().Name} failed: {ex}"));
        Simulation = new Simulation(config, new Spg.Core.Randomness.SeededRandom(seed), bus, seed);
    }

    public long Seed { get; }

    public Simulation Simulation { get; }

    /// <summary>Subscribes for the lifetime of this session.</summary>
    public void On<T>(Action<T> handler)
        where T : IDomainEvent => _subscriptions.Add(Simulation.Events.Subscribe(handler));

    public void Dispose()
    {
        foreach (var s in _subscriptions)
        {
            s.Dispose();
        }

        _subscriptions.Clear();
    }
}
