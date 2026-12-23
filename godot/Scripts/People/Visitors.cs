using Godot;
using Spg.Core;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// People on the road who do not live here (F1): strangers waiting while their card is open – as many as it says – and
/// raiders. Core has no villagers for them, so they exist only in the view: they cannot be picked, counted or smitten.
/// When some are let in, the new villagers start from where these stood; the rest walk back into the forest.
/// </summary>
public sealed class Visitors
{
    /// <summary>The road leaves the valley on the left; strangers wait this many tiles outside it, in the open.</summary>
    public const float WaitTiles = 2.2f;

    /// <summary>Where the road comes out of the trees: people appear and vanish this many tiles outside the valley.</summary>
    public const float ForestTiles = 7;

    /// <summary>Raiders shown when nobody was seen turned away in this session (Core does not say how many come).</summary>
    private const int DefaultRaiders = 4;

    /// <summary>Game hours raiders spend at the stockpile.</summary>
    private const float RaidHours = 6;

    private readonly List<Walker> _all = new();
    private TileMapping _map = new(32);
    private int _roadY;
    private int _nextId = -1;
    private int _turnedAway;

    /// <summary>Everyone on the road, drawn like villagers.</summary>
    public IReadOnlyList<Walker> All => _all;

    public void Reset(TileMapping map, int roadY)
    {
        _map = map;
        _roadY = roadY;
        _all.Clear();
        _turnedAway = 0;
    }

    /// <summary>Strangers of the open card <paramref name="demandId"/> still standing there.</summary>
    public int Waiting(int demandId) => _all.Count(w => w.Card == demandId && !w.Leaving);

    /// <summary>Where whoever settles comes from: a waiting stranger's place if they were let in, else the forest road.</summary>
    public Vector2 Arrive(bool invited)
    {
        var i = invited ? _all.FindIndex(w => w.Card is not null && !w.Leaving) : -1;
        if (i < 0)
        {
            return Road(-ForestTiles, _nextId--);
        }

        var at = _all[i].Position;
        _all.RemoveAt(i);
        return at;
    }

    /// <summary>Raiders come running for the stockpile and are gone again; <paramref name="there"/> runs as each gets there.</summary>
    public void Raid(Vector2 stockpile, Action<Vector2> there)
    {
        for (var n = _turnedAway > 0 ? _turnedAway : DefaultRaiders; n > 0; n--)
        {
            var w = Add(null);
            w.Target = w.Wanted = stockpile + new Vector2(_map.Jitter(w.Id).X * 3, _map.TileSize + _map.Jitter(w.Id).Y);
            w.Called = true;
            w.Stay = RaidHours;
            w.WhenThere = () => there(w.Position);
        }
    }

    /// <summary>As many wait as the open strangers card says; whoever's card is closed walks off.</summary>
    public void Sync(Simulation sim, bool atOnce)
    {
        foreach (var demand in sim.State.Demands.Open)
        {
            if (demand is Strangers strangers && !_all.Exists(w => w.Card == strangers.Id))
            {
                for (var i = 0; i < strangers.Count; i++)
                {
                    var w = Add(strangers.Id);
                    var at = Road(-WaitTiles, w.Id);
                    w.Target = w.Wanted = at;
                    if (atOnce)
                    {
                        Gait.Place(w, at, Activity.Idle);
                    }
                }
            }
        }

        var turned = 0;
        foreach (var w in _all)
        {
            if (w.Card is { } card && !w.Leaving && sim.State.Demands.Find<Demand>(card) is null)
            {
                Leave(w);
                turned++;
            }
        }

        _turnedAway = turned > 0 ? turned : _turnedAway;
    }

    /// <summary>One frame of walking for everyone on the road.</summary>
    public void Step(float seconds, float hours)
    {
        for (var i = _all.Count - 1; i >= 0; i--)
        {
            var w = _all[i];
            Gait.Step(w, seconds, hours, _map.TileSize);
            if (w.Card is null && !w.Leaving && !w.Called)
            {
                Leave(w); // a raider has what they came for
            }
            else if (w.Leaving && !w.Moving)
            {
                _all.RemoveAt(i);
            }
        }
    }

    public Walker? Find(int id) => _all.Find(w => w.Id == id);

    private Walker Add(int? card)
    {
        var id = _nextId--;
        var w = new Walker
        {
            Id = id, Card = card, Sex = id % 2 == 0 ? Sex.Female : Sex.Male, Stage = LifeStage.Adult, Activity = Activity.Idle, WantedActivity = Activity.Idle,
            Hair = VillagerArt.HairFor(id), Clothes = VillagerArt.ClothesFor(id), Position = Road(-ForestTiles, id),
        };
        _all.Add(w);
        return w;
    }

    private void Leave(Walker w)
    {
        w.Leaving = true;
        w.Called = false;
        w.Stay = 0;
        w.Target = w.Wanted = Road(-ForestTiles, w.Id);
        w.Moving = true;
    }

    /// <summary>A spot on the road <paramref name="tiles"/> right of the valley's left edge, spread out by <paramref name="id"/>.</summary>
    private Vector2 Road(float tiles, int id) =>
        new Vector2(tiles + (Gait.Fraction(id, 1) * 1.6f) - 0.8f, _roadY + 0.5f + ((Gait.Fraction(id, 2) - 0.5f) * 2.4f)) * _map.TileSize;
}
