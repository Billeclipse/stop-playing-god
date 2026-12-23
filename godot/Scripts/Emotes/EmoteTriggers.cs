using Godot;
using Spg.Core;
using Spg.Core.Events;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Turns what Core already publishes into emote balloons (D93) – nothing here decides anything about the town:
/// <list type="bullet">
/// <item><c>LawBroken</c> → "!" over the breaker; <c>ActWitnessed</c> → "!" over a few of those who saw it;</item>
/// <item><c>TaleSpread</c> → "…" travelling from who tells to who listens;</item>
/// <item><c>Quarrelled</c> → anger over both;</item>
/// <item><c>DeathMourned</c> → sad over each mourner and the house of whoever lost a partner or child, and again while a mourner kneels at the temple;</item>
/// <item><c>FriendsChatted</c> → music over both friends;</item>
/// <item><c>RiotBroke</c> → anger over the people the riot caught (<see cref="VillagersLayer.Riot"/>), as long as it lasts;</item>
/// <item><c>CoupleFormed</c> → hearts over both;</item>
/// <item>state after ticks: food over whoever just reached Core's "hungry" level (<c>chaos.hungryLevel</c>), zZz over every house with someone asleep inside.</item>
/// </list>
/// While the town is lost or a riot is on (<see cref="Hushed"/>, D94) no hearts or music start, and the layer hides
/// any still alive.
/// Scratch sets are reused, so scanning allocates nothing per frame.
/// </summary>
public sealed class EmoteTriggers
{
    /// <summary>At most this many witnesses of one act show a "!": a busy stockpile has a hundred.</summary>
    public const int WitnessesShown = 6;

    /// <summary>At most this many friends are shown hearing one tale.</summary>
    private const int TellingsShown = 3;

    private const float QuarrelHours = 8;

    private readonly HashSet<int> _hungry = new();
    private readonly HashSet<int> _stillHungry = new();
    private readonly HashSet<int> _asleep = new();
    private EmoteLayer _layer = null!;
    private VillagersLayer _villagers = null!;
    private Simulation _sim = null!;
    private long _riotTick = long.MinValue / 2;

    /// <summary>
    /// True while the town is lost (Core's <c>State.IsLost</c>) or a riot is on – within
    /// <see cref="VillagersLayer.RiotHours"/> game hours of Core's last <c>RiotBroke</c>. No new rule: both come from
    /// what Core reports; this only decides which balloons fit the mood.
    /// </summary>
    public bool Hushed => _sim is not null && (_sim.State.IsLost || _sim.State.Tick - _riotTick < VillagersLayer.RiotHours);

    /// <summary>Wires a new world's events to the layer.</summary>
    public void Bind(GameSession session, EmoteLayer layer, VillagersLayer villagers)
    {
        _layer = layer;
        _villagers = villagers;
        _sim = session.Simulation;
        _hungry.Clear();
        _riotTick = long.MinValue / 2;
        session.On<LawBroken>(e => _layer.Trigger(EmoteKind.Alert, e.VillagerId));
        session.On<ActWitnessed>(e =>
        {
            var shown = 0;
            foreach (var id in e.WitnessIds)
            {
                if (_villagers.IsDrawn(id))
                {
                    _layer.Trigger(EmoteKind.Alert, id);
                    if (++shown == WitnessesShown)
                    {
                        break;
                    }
                }
            }
        });
        session.On<TaleSpread>(e =>
        {
            foreach (var told in e.Told.Take(TellingsShown))
            {
                _layer.TriggerBetween(EmoteKind.Gossip, told.TellerId, told.ListenerId);
            }
        });
        session.On<Quarrelled>(e =>
        {
            _layer.Trigger(EmoteKind.Anger, e.HolderId, QuarrelHours);
            _layer.Trigger(EmoteKind.Anger, e.TargetId, QuarrelHours);
        });
        session.On<CoupleFormed>(e =>
        {
            if (Hushed)
            {
                return;
            }

            _layer.Trigger(EmoteKind.Heart, e.FemaleId);
            _layer.Trigger(EmoteKind.Heart, e.MaleId);
        });
        session.On<FriendsChatted>(e =>
        {
            if (Hushed)
            {
                return;
            }

            _layer.Trigger(EmoteKind.Music, e.VillagerId);
            _layer.Trigger(EmoteKind.Music, e.FriendId);
        });
        session.On<DeathMourned>(Mourn);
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

    /// <summary>Reads Core's state after this frame's ticks: who just got hungry, who mourns at the temple, which houses sleep.</summary>
    public void AfterTicks()
    {
        var state = _sim.State;
        var hungryLevel = _sim.Config.Chaos.HungryLevel;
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

            if (v.Activity == Activity.Mourn && _layer.KindOf(v.Id) is null)
            {
                _layer.Trigger(EmoteKind.Sad, v.Id);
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

    /// <summary>Everyone Core says mourns, and the houses that lost a partner or child (one death can touch most roofs of a big family).</summary>
    private void Mourn(DeathMourned e)
    {
        foreach (var id in e.MournerIds)
        {
            _layer.Trigger(EmoteKind.Sad, id);
            if (_sim.Context.FindVillager(id) is { HomeId: { } home } v && v.Griefs.Exists(g => g.DeadId == e.DeadId && g.Bond is Bond.Partner or Bond.Child))
            {
                _layer.TriggerHouse(EmoteKind.Sad, home);
            }
        }
    }
}
