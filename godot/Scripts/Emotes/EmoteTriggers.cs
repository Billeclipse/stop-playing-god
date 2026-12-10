using Godot;
using Spg.Core;
using Spg.Core.Events;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Turns what Core already publishes into emote balloons (D93) – nothing here decides anything about the town:
/// <list type="bullet">
/// <item><c>LawBroken</c> → "!" over the breaker;</item>
/// <item><c>VillagerDied</c> → sad over their household and anyone standing right next to where they were;</item>
/// <item><c>RiotBroke</c> → anger over the people the riot caught (<see cref="VillagersLayer.Riot"/>), as long as it lasts;</item>
/// <item><c>CoupleFormed</c> → hearts over both;</item>
/// <item>state after ticks: food over whoever just reached Core's "hungry" level (<c>chaos.hungryLevel</c>), music over
/// whoever just started socialising on the plaza, zZz over every house with someone asleep inside.</item>
/// </list>
/// While the town is lost or a riot is on (<see cref="Hushed"/>, D94) no hearts or music start, and the layer hides
/// any still alive.
/// Scratch sets are reused, so scanning allocates nothing per frame.
/// </summary>
public sealed class EmoteTriggers
{
    /// <summary>At most this many mourners per death (a fire or a mob can kill several at once).</summary>
    private const int MaxMourners = 8;

    private readonly HashSet<int> _hungry = new();
    private readonly HashSet<int> _stillHungry = new();
    private readonly HashSet<int> _asleep = new();
    private EmoteLayer _layer = null!;
    private VillagersLayer _villagers = null!;
    private Simulation _sim = null!;
    private TileMapping _map = new(32);
    private long _riotTick = long.MinValue / 2;

    /// <summary>
    /// True while the town is lost (Core's <c>State.IsLost</c>) or a riot is on – within
    /// <see cref="VillagersLayer.RiotHours"/> game hours of Core's last <c>RiotBroke</c>. No new rule: both come from
    /// what Core reports; this only decides which balloons fit the mood.
    /// </summary>
    public bool Hushed => _sim is not null && (_sim.State.IsLost || _sim.State.Tick - _riotTick < VillagersLayer.RiotHours);

    /// <summary>Wires a new world's events to the layer.</summary>
    public void Bind(GameSession session, EmoteLayer layer, VillagersLayer villagers, TileMapping map)
    {
        _layer = layer;
        _villagers = villagers;
        _sim = session.Simulation;
        _map = map;
        _hungry.Clear();
        _riotTick = long.MinValue / 2;
        session.On<LawBroken>(e => _layer.Trigger(EmoteKind.Alert, e.VillagerId));
        session.On<CoupleFormed>(e =>
        {
            if (Hushed)
            {
                return;
            }

            _layer.Trigger(EmoteKind.Heart, e.FemaleId);
            _layer.Trigger(EmoteKind.Heart, e.MaleId);
        });
        session.On<VillagerDied>(Mourn);
        session.On<RiotBroke>(e =>
        {
            _riotTick = e.Tick;
            // Main has already marked who the riot caught (VillagersLayer.Riot); they are angry while it lasts.
            foreach (var w in _villagers.All)
            {
                if (w.Riot > 0)
                {
                    _layer.Trigger(EmoteKind.Anger, w.Id, w.Riot);
                }
            }
        });
    }

    /// <summary>Reads Core's state after this frame's ticks: who just got hungry, who just joined the plaza, which houses sleep.</summary>
    public void AfterTicks()
    {
        var state = _sim.State;
        var hungryLevel = _sim.Config.Chaos.HungryLevel;
        var plaza = _sim.Layout.Plaza;
        var hushed = Hushed;
        _stillHungry.Clear();
        _asleep.Clear();
        foreach (var v in state.Villagers)
        {
            if (v.Needs.Hunger >= hungryLevel)
            {
                _stillHungry.Add(v.Id);
                if (!_hungry.Contains(v.Id))
                {
                    _layer.Trigger(EmoteKind.Hungry, v.Id);
                }
            }

            if (!hushed && v.Activity == Activity.Socialise && v.PreviousActivity != Activity.Socialise
                && Math.Abs(v.Tile.X - plaza.X) <= 1 && Math.Abs(v.Tile.Y - plaza.Y) <= 1)
            {
                _layer.Trigger(EmoteKind.Music, v.Id);
            }

            if (v.Activity == Activity.Sleep && v.HomeId is { } home)
            {
                _asleep.Add(home);
            }
        }

        _hungry.Clear();
        _hungry.UnionWith(_stillHungry);
        foreach (var house in _asleep)
        {
            if (!_layer.HasHouseEmote(house))
            {
                _layer.TriggerHouse(EmoteKind.Sleep, house);
            }
        }
    }

    /// <summary>The household and whoever stood within a tile and a half of the dead grieve (not at THE RESET – everyone goes).</summary>
    private void Mourn(VillagerDied e)
    {
        if (e.Cause == DeathCause.Reset || _villagers.WalkerOf(e.VillagerId) is not { } dead)
        {
            return;
        }

        var near = _map.TileSize * 1.5f;
        var mourners = 0;
        foreach (var w in _villagers.All)
        {
            if (w.Id == dead.Id || mourners >= MaxMourners)
            {
                continue;
            }

            var household = dead.HomeId is { } home && w.HomeId == home;
            if (household || w.Position.DistanceTo(dead.Position) <= near)
            {
                _layer.Trigger(EmoteKind.Sad, w.Id);
                mourners++;
            }
        }
    }
}
