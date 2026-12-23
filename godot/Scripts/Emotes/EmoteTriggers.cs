using Godot;
using Spg.Core;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Turns what Core already publishes into emote balloons (D93) – nothing here decides anything about the town:
/// <list type="bullet">
/// <item><c>LawBroken</c> → "!" over the breaker – a thief first hurries to the stockpile Core has them at (F1) – and <c>ActWitnessed</c> → "!" over a few of those who saw it, there;</item>
/// <item><c>TaleSpread</c> → "…" travelling from who tells to who listens;</item>
/// <item><c>Quarrelled</c> → anger over both, and for a fight dust between them once they stand together (<see cref="Meetings"/>);</item>
/// <item><c>DeathMourned</c> → sad over each mourner and the house of whoever lost a partner or child, and again while a mourner kneels at the temple;</item>
/// <item><c>FriendsChatted</c> → music over both friends;</item>
/// <item><c>RiotBroke</c> → anger over the people the riot caught (<see cref="VillagersLayer.Riot"/>), as long as it lasts;</item>
/// <item><c>MealGiven</c> → food travelling from giver to receiver, <c>DefianceStirred</c> → anger from a ringleader to the friend, <c>ProphetRose</c> and a prophet's card → "!" over the prophet (I3);</item>
/// <item><c>CoupleFormed</c> → hearts over both;</item>
/// <item>state after ticks: food over whoever just reached Core's "hungry" level (<c>chaos.hungryLevel</c>), zZz over every house with someone asleep inside; music and hearts over people who enjoy a Rest Day or worship.</item>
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

    /// <summary>Game hours a thief, a witness or someone who fights stays where it happened.</summary>
    private const float SceneHours = 6;

    /// <summary>At most this many new balloons an hour over people enjoying a Rest Day or worship.</summary>
    private const int JoyPerHour = 2;

    /// <summary>Short, so a small town's temple is not buried under hearts.</summary>
    private const float JoyHours = 3;

    // Which "!" come first when there are more than fit: a card's subject, a thief, who saw it, then everyone else.
    private const int SubjectBoost = 3;
    private const int TheftBoost = 2;
    private const int WitnessBoost = 1;

    /// <summary>Joy ranks above hunger and anger over chatter, but below grief and the law broken.</summary>
    private const int JoyBoost = 18;

    private readonly HashSet<int> _hungry = new();
    private readonly HashSet<int> _stillHungry = new();
    private readonly HashSet<int> _asleep = new();
    private EmoteLayer _layer = null!;
    private VillagersLayer _villagers = null!;
    private Simulation _sim = null!;
    private long _riotTick = long.MinValue / 2;
    private FxLayer _fx = null!;

    /// <summary>
    /// True while the town is lost (Core's <c>State.IsLost</c>) or a riot is on – within
    /// <see cref="VillagersLayer.RiotHours"/> game hours of Core's last <c>RiotBroke</c>. No new rule: both come from
    /// what Core reports; this only decides which balloons fit the mood.
    /// </summary>
    public bool Hushed => _sim is not null && (_sim.State.IsLost || _sim.State.Tick - _riotTick < VillagersLayer.RiotHours);

    /// <summary>Wires a new world's events to the layer.</summary>
    public void Bind(GameSession session, EmoteLayer layer, VillagersLayer villagers, FxLayer fx)
    {
        _fx = fx;
        _layer = layer;
        _villagers = villagers;
        _sim = session.Simulation;
        _hungry.Clear();
        _riotTick = long.MinValue / 2;
        session.On<LawBroken>(e =>
        {
            if (e.Law == NoStealingLaw.Key)
            {
                _villagers.Call(e.VillagerId, SceneHours, () => Alert(e.VillagerId, TheftBoost));
            }
            else
            {
                Alert(e.VillagerId, 0);
            }
        });
        session.On<ActWitnessed>(e =>
        {
            var shown = 0;
            foreach (var id in e.WitnessIds)
            {
                _villagers.Call(id, SceneHours, () => _layer.Trigger(EmoteKind.Alert, id, boost: WitnessBoost));
                if (++shown == WitnessesShown)
                {
                    break;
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
        session.On<MealGiven>(e => _layer.TriggerBetween(EmoteKind.Hungry, e.GiverId, e.ReceiverId));
        session.On<DefianceStirred>(e => _layer.TriggerBetween(EmoteKind.Anger, e.LeaderId, e.FriendId));
        session.On<ProphetRose>(e => _layer.Trigger(EmoteKind.Alert, e.VillagerId, boost: SubjectBoost));
        session.On<DemandRaised>(e =>
        {
            if (_sim.State.Demands.Find<Prophecy>(e.DemandId) is { } claim)
            {
                _layer.Trigger(EmoteKind.Alert, claim.ProphetId, boost: SubjectBoost);
            }
        });
        session.On<Quarrelled>(e =>
        {
            if (e.Fight)
            {
                Rage(e); // on the way too: they are angry wherever they are, only the dust needs both
                _villagers.Meet(e.HolderId, e.TargetId, QuarrelHours, at =>
                {
                    Rage(e);
                    _fx.Scuffle(at);
                });
                return;
            }

            foreach (var id in (ReadOnlySpan<int>)[e.HolderId, e.TargetId])
            {
                _villagers.Call(id, QuarrelHours, () => _layer.Trigger(EmoteKind.Anger, id, QuarrelHours));
            }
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

        ShowJoy();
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

    private void Rage(Quarrelled e)
    {
        _layer.Trigger(EmoteKind.Anger, e.HolderId, QuarrelHours);
        _layer.Trigger(EmoteKind.Anger, e.TargetId, QuarrelHours);
    }

    private void Alert(int id, int boost)
    {
        var subject = _villagers.IsPraying(id);
        _villagers.FlashLawBroken(id, always: subject || boost > 0);
        _layer.Trigger(EmoteKind.Alert, id, boost: subject ? SubjectBoost : boost);
    }

    /// <summary>A Rest Day at the plaza and the daily worship are what those laws give: a few people show it, others each hour.</summary>
    private void ShowJoy()
    {
        var state = _sim.State;
        var rest = state.IsLawActive(RestDayLaw.Key) && _sim.Clock.IsRestDay(state.Tick);
        var worship = state.IsLawActive(WorshipLaw.Key);
        if (Hushed || (!rest && !worship))
        {
            return;
        }

        var all = _villagers.All;
        var shown = 0;
        for (var i = 0; i < all.Count && shown < JoyPerHour; i++)
        {
            var w = all[(int)((state.Tick * 7) + i) % all.Count];
            var happy = (rest && w.Activity == Activity.Socialise) || (worship && w.Activity == Activity.Worship);
            if (happy && !w.Moving && _villagers.IsDrawn(w) && _layer.KindOf(w.Id) is null)
            {
                _layer.Trigger(shown++ % 2 == 0 ? EmoteKind.Music : EmoteKind.Heart, w.Id, JoyHours, JoyBoost);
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
