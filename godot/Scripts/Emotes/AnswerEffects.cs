using Godot;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.World;

namespace StopPlayingGod;

/// <summary>
/// Shows every answer on the map (F1): "Welcome" once felt like nothing happened. Whatever a card's option or a decree
/// does, something shows at the right person, house or gate at once – a heart, a sad or angry balloon, sparkles, dust –
/// on top of what the event itself already draws. Only what Core says happened; never whether it was right: the same
/// answer looks the same whatever the Verdict will think of it.
/// </summary>
public sealed class AnswerEffects
{
    /// <summary>Game hours whoever was answered stands still and is drawn, even at home (~1.8 s at 1×).</summary>
    private const float ShowHours = 8;

    /// <summary>At most this many of a mob are shown angry.</summary>
    private const int MobShown = 5;

    private const float MobTiles = 5;

    private readonly Dictionary<int, Demand> _open = new();
    private readonly List<(int Id, EmoteKind Kind, bool Sparkle)> _faces = new();
    private EmoteLayer _emotes = null!;
    private VillagersLayer _villagers = null!;
    private FxLayer _fx = null!;
    private TileMapping _map = null!;
    private GameSession _session = null!;

    public void Bind(GameSession session, EmoteLayer emotes, VillagersLayer villagers, FxLayer fx, TileMapping map)
    {
        (_session, _emotes, _villagers, _fx, _map) = (session, emotes, villagers, fx, map);
        session.On<DemandRaised>(e =>
        {
            if (session.Simulation.State.Demands.Find<Demand>(e.DemandId) is { } demand)
            {
                _open[e.DemandId] = demand; // it has left Core's queue by the time its answer is published
            }
        });
        session.On<DemandAnswered>(e => Closed(e.DemandId, e.OptionId, e.Judgment));
        session.On<DemandTimedOut>(e => Closed(e.DemandId, e.OptionId, e.Judgment));
        session.On<DemandDropped>(e => _open.Remove(e.DemandId));
        session.On<PetitionGranted>(e => Face(e.VillagerId, EmoteKind.Heart, sparkle: true));
        session.On<PetitionLapsed>(e => Face(e.VillagerId, EmoteKind.Sad));
        session.On<VillagerArrived>(e =>
        {
            _villagers.Arrive(e.VillagerId, e.Invited);
            if (e.Invited)
            {
                Face(e.VillagerId, EmoteKind.Heart, sparkle: true);
            }
        });
        session.On<HouseBuilt>(e => _fx.Scuffle(_map.HouseCentre(e.Tile) + new Vector2(0, _map.TileSize)));
        session.On<LawChanged>(e => _fx.Decree(_map.Centre(session.Simulation.Layout.Plaza), e.Enabled));
        session.On<EchoFired>(e =>
        {
            if (e.Kind == ScheduledEcho.Raid)
            {
                _villagers.Visitors.Raid(_map.Centre(session.Simulation.Layout.Stockpile), _fx.Scuffle);
            }
        });
    }

    /// <summary>After this frame's ticks, once newcomers stand on the map: the faces of everyone just answered.</summary>
    public void AfterTicks()
    {
        foreach (var (id, kind, sparkle) in _faces)
        {
            _villagers.Spotlight(id, ShowHours);
            _emotes.Trigger(kind, id, ShowHours, EmoteLayer.Answer);
            if (sparkle && _villagers.PositionOf(id) is { } at)
            {
                _fx.Sparkle(at);
            }
        }

        _faces.Clear();
        foreach (var w in _villagers.Visitors.All)
        {
            var face = w.Leaving && w.Card is not null ? EmoteKind.Sad : w.Called && w.Card is null ? EmoteKind.Anger : (EmoteKind?)null;
            if (face is { } kind && _emotes.KindOf(w.Id) is null)
            {
                _emotes.Trigger(kind, w.Id, ShowHours, EmoteLayer.Answer);
            }
        }
    }

    private void Closed(int demandId, string option, DemandJudgment judgment)
    {
        if (!_open.Remove(demandId, out var demand))
        {
            return;
        }

        switch (demand, option)
        {
            case (Trial t, Trial.PardonOption): Face(t.CulpritId, EmoteKind.Heart, sparkle: true); break;
            case (Trial t, Trial.TownOption):
                Face(t.CulpritId, EmoteKind.Sad);
                if (judgment == DemandJudgment.Wrong)
                {
                    Mob(t.CulpritId); // the feed says "a mob" too: only a mob is judged so
                }

                break;
            case (Confession c, Confession.AbsolveOption): Face(c.ConfessorId, EmoteKind.Heart, sparkle: true); break;
            case (Confession c, Confession.PenanceOption): Face(c.ConfessorId, EmoteKind.Sad); break;
            case (Ringleader r, Ringleader.InspireOption): Face(r.LeaderId, EmoteKind.Heart, sparkle: true); break;
            case (Ringleader r, Ringleader.BurnOutOption): Face(r.LeaderId, EmoteKind.Anger); break;
            case (Prophecy p, Prophecy.ConfirmOption): Face(p.ProphetId, EmoteKind.Heart, sparkle: true); break;
            case (Prophecy p, Prophecy.DenounceOption): Face(p.ProphetId, EmoteKind.Sad); break;
            case (Prophecy p, Prophecy.StandOption): Face(p.ProphetId, EmoteKind.Gossip); break;
            case (Feud f, Feud.SideAOption): Side(f.AId, f.BId); break;
            case (Feud f, Feud.SideBOption): Side(f.BId, f.AId); break;
            case (Feud f, Feud.PeaceOption):
                Face(f.AId, EmoteKind.Heart, sparkle: true);
                Face(f.BId, EmoteKind.Heart, sparkle: true);
                break;
            case (Feud f, Feud.FightOption):
                Face(f.AId, EmoteKind.Anger);
                Face(f.BId, EmoteKind.Anger);
                break;
        }
    }

    private void Side(int favoured, int other)
    {
        Face(favoured, EmoteKind.Heart, sparkle: true);
        Face(other, EmoteKind.Anger);
    }

    /// <summary>Dust where the accused stands – they may be gone when the hour ends – and anger over those around them.</summary>
    private void Mob(int culprit)
    {
        if (_villagers.PositionOf(culprit) is not { } at)
        {
            return;
        }

        _fx.Scuffle(at);
        var shown = 0;
        foreach (var w in _villagers.All)
        {
            if (shown < MobShown && w.Id != culprit && _villagers.IsDrawn(w) && w.Position.DistanceTo(at) < MobTiles * _map.TileSize)
            {
                Face(w.Id, EmoteKind.Anger);
                shown++;
            }
        }
    }

    private void Face(int id, EmoteKind kind, bool sparkle = false) => _faces.Add((id, kind, sparkle));
}
