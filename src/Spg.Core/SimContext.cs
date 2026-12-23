using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.Time;
using Spg.Core.World;

namespace Spg.Core;

/// <summary>
/// Everything a system or command may touch during a tick, bundled so system signatures stay tiny and so
/// there is exactly one way to reach state, randomness and events (no globals).
/// </summary>
public sealed class SimContext
{
    private readonly Dictionary<int, Villager> _villagersById = new();

    /// <summary>Creates a context over an existing state.</summary>
    public SimContext(GameConfig config, TownState state, IRandom random, IEventBus events)
    {
        Config = config;
        State = state;
        Random = random;
        Events = events;
        Clock = new GameClock(config.Time);
        Ages = new AgeScale(config.Aging, Clock);
        Layout = new TownLayout(config.Layout);
        Factory = new VillagerFactory(config, random);
        RebuildIndex();
    }

    public GameConfig Config { get; }

    public TownState State { get; }

    public IRandom Random { get; }

    public IEventBus Events { get; }

    public GameClock Clock { get; }

    public AgeScale Ages { get; }

    public TownLayout Layout { get; }

    public VillagerFactory Factory { get; }

    public TownCensus Census { get; } = new();

    /// <summary>The tick being processed.</summary>
    public long Tick => State.Tick;

    /// <summary>Absolute in-game hour at the start of the current tick.</summary>
    public long Hour => Clock.HoursAt(State.Tick);

    /// <summary>In-game hours that pass during one tick (multiply per-hour rates by this).</summary>
    public int HoursPerTick => Clock.HoursPerTick;

    /// <summary>Prepares derived data at the start of a tick.</summary>
    public void BeginTick()
    {
        RebuildIndex();
        Census.Refresh(State);
    }

    public Villager? FindVillager(int? id) =>
        id is { } key && _villagersById.TryGetValue(key, out var v) ? v : null;

    public House? FindHouse(int? id) => id is null ? null : State.Houses.Find(h => h.Id == id);

    /// <summary>Adds a villager (birth or arrival) to the town and the lookup index.</summary>
    public void AddVillager(Villager villager)
    {
        State.Villagers.Add(villager);
        _villagersById[villager.Id] = villager;
        State.Stats.PeakPopulation = Math.Max(State.Stats.PeakPopulation, State.Villagers.Count);
    }

    /// <summary>Removes a villager from the town and the index (deaths only – use the death system).</summary>
    public void RemoveVillager(Villager villager)
    {
        State.Villagers.Remove(villager);
        _villagersById.Remove(villager.Id);
    }

    public void Publish(IDomainEvent domainEvent) => Events.Publish(domainEvent);

    /// <summary>Ends the run (once). Further ticks do nothing.</summary>
    public void EndRun(RunEndReason reason)
    {
        if (State.RunEnded)
        {
            return;
        }

        State.RunEnded = true;
        State.EndReason = reason;
        Publish(new RunEnded(State.Tick, reason));
    }

    /// <summary>Spends Divine Power, or publishes a rejection and returns false.</summary>
    public bool TrySpendPower(double cost, string command)
    {
        if (State.DivinePower + 1e-9 < cost)
        {
            Publish(new CommandRejected(Tick, command, $"Needs {cost:0} Divine Power, has {State.DivinePower:0}."));
            return false;
        }

        State.DivinePower = Math.Max(0, State.DivinePower - cost);
        return true;
    }

    /// <summary>
    /// Rejects a power aimed at someone dead or dying: by name while it is known, else without a word (the feed shows
    /// nothing then) – never by id (QA B05).
    /// </summary>
    public void RejectGone(string command, int villagerId) =>
        Publish(new CommandRejected(Tick, command, FindVillager(villagerId) is { } v ? $"{v.FullName} is no longer alive." : string.Empty));

    /// <summary>Villagers within <paramref name="radius"/> tiles (Chebyshev) of <paramref name="centre"/>.</summary>
    public IEnumerable<Villager> VillagersNear(TilePos centre, int radius) =>
        State.Villagers.Where(v => Math.Max(Math.Abs(v.Tile.X - centre.X), Math.Abs(v.Tile.Y - centre.Y)) <= radius);

    /// <summary>The one place an age in years comes from: not the calendar years lived, children grow up faster (D133).</summary>
    public double YearsOld(Villager villager) => Ages.YearsOld(villager.AgeHours);

    private void RebuildIndex()
    {
        _villagersById.Clear();
        foreach (var v in State.Villagers)
        {
            _villagersById[v.Id] = v;
        }
    }
}
