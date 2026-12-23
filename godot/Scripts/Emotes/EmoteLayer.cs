using Godot;

namespace StopPlayingGod;

/// <summary>
/// Emote balloons over the town's people (Emotes Pack pixel style, D93) and the selection marker. Triggers come from
/// <see cref="EmoteTriggers"/> (Core's events and state only). Balloons live in a fixed pool and last a short span of
/// GAME hours, so they freeze while paused. Each frame at most <see cref="Budget"/> are drawn – of those whose anchor is
/// drawn and on screen, the highest priority first, then the newest (violence &gt; grief &gt; anger &gt; hunger &gt; love &gt;
/// chatter) – so a town of 400 shows its loudest moments, not noise. Balloons never overlap: where two would, only the
/// more important one is drawn (so a chatting crowd shows a few notes, not a heap). One balloon per villager or house:
/// a new one replaces it only if it matters as much or more. Lives in the map's overlay layer, above the night tint, so balloons
/// read at night. Presentation only.
/// </summary>
public sealed partial class EmoteLayer : Node2D
{
    public const int PoolSize = 160;

    /// <summary>At most this many "!" on screen: a law half the town breaks must not cover it in red (F1).</summary>
    public const int MaxAlerts = 5;

    /// <summary>Boost of a balloon that shows what the god just did: drawn before anything else, and never hushed.</summary>
    public const int Answer = 100;

    private readonly Emote[] _pool = new Emote[PoolSize];
    private readonly Dictionary<EmoteKind, SpriteSet> _sprites = new();
    /// <summary>How many of the best candidates are looked at for the budget (some are skipped for overlapping).</summary>
    private const int CandidatesPerSlot = 4;

    private int[] _shown = [];
    private Vector2[] _shownAt = [];
    private int[] _candidates = [];
    private Vector2[] _candidateAt = [];
    private int _candidateCount;
    private TileMapping _map = new(32);
    private GameClock? _clock;
    private VillagersLayer? _villagers;
    private SpriteSet? _marker;
    private Vector2? _markerAt;

    /// <summary>Where balloons can go (swapped by the SmokeTest for synthetic anchors).</summary>
    public IEmoteAnchors? Anchors { get; set; }

    /// <summary>The visible part of the world (Main sets it each frame): balloons off screen do not use the budget.</summary>
    public Rect2 View { get; set; }

    /// <summary>
    /// True while the town is lost or a riot is on (Main sets it each frame from <see cref="EmoteTriggers.Hushed"/>):
    /// the light balloons – chatter and love – are not drawn then (D94), the rest are.
    /// </summary>
    public bool Hushed { get; set; }

    /// <summary>At most this many balloons on screen (catalog <c>people.emoteBudget</c>).</summary>
    public int Budget => _shown.Length;

    /// <summary>Balloons in the pool (alive, drawn or not).</summary>
    public int Active { get; private set; }

    /// <summary>The most balloons the pool ever held at once.</summary>
    public int Peak { get; private set; }

    /// <summary>Triggers dropped because the pool was full of more important ones.</summary>
    public int Dropped { get; private set; }

    /// <summary>Balloons drawn this frame (≤ <see cref="Budget"/>).</summary>
    public int ShownCount { get; private set; }

    /// <summary>Balloon <paramref name="index"/> of those drawn this frame (highest priority first).</summary>
    public Emote Shown(int index) => _pool[_shown[index]];

    public void Bind(SpriteCatalog catalog, TileMapping map, GameClock clock, VillagersLayer villagers, IEmoteAnchors anchors)
    {
        _map = map;
        _clock = clock;
        _villagers = villagers;
        Anchors = anchors;
        _marker = catalog.Get(SpriteKeys.SelectionMarker);
        foreach (var kind in EmoteKinds.All)
        {
            _sprites[kind] = catalog.Get(EmoteKinds.Key(kind));
        }

        var budget = Math.Max(1, catalog.People.EmoteBudget);
        if (_shown.Length != budget)
        {
            _shown = new int[budget];
            _shownAt = new Vector2[budget];
            _candidates = new int[budget * CandidatesPerSlot];
            _candidateAt = new Vector2[budget * CandidatesPerSlot];
        }

        Clear();
    }

    /// <summary>A new world (or a test): every balloon goes.</summary>
    public void Clear()
    {
        Array.Clear(_pool);
        Active = 0;
        ShownCount = 0;
        _markerAt = null;
        QueueRedraw();
    }

    /// <summary>A balloon over villager <paramref name="villagerId"/> for <paramref name="hours"/> game hours (the kind's span if null); <paramref name="boost"/> ranks it above its kind.</summary>
    public void Trigger(EmoteKind kind, int villagerId, float? hours = null, int boost = 0) => Add(kind, villagerId, onHouse: false, hours, boost: boost);

    /// <summary>A balloon that travels from one villager's head to another's while it lasts (a tale being told).</summary>
    public void TriggerBetween(EmoteKind kind, int fromId, int toId) => Add(kind, toId, onHouse: false, hours: null, fromId);

    /// <summary>A balloon over house <paramref name="houseId"/> (zZz).</summary>
    public void TriggerHouse(EmoteKind kind, int houseId, float? hours = null) => Add(kind, houseId, onHouse: true, hours);

    /// <summary>Does the house have a balloon right now?</summary>
    public bool HasHouseEmote(int houseId) => Find(houseId, onHouse: true) >= 0;

    /// <summary>The kind of the villager's balloon, if they have one in the pool.</summary>
    public EmoteKind? KindOf(int villagerId)
    {
        var i = Find(villagerId, onHouse: false);
        return i >= 0 ? _pool[i].Kind : null;
    }

    public override void _Process(double delta)
    {
        Refresh();
        QueueRedraw();
    }

    /// <summary>
    /// Ends expired balloons and picks this frame's: anchored (drawn) and on screen, best first, none overlapping a
    /// better one, at most <see cref="Budget"/> and at most <see cref="MaxAlerts"/> "!".
    /// </summary>
    public void Refresh()
    {
        var now = _clock?.Now ?? 0;
        var active = 0;
        _candidateCount = 0;
        var view = View.Grow(_map.TileSize);
        for (var i = 0; i < _pool.Length; i++)
        {
            ref var e = ref _pool[i];
            if (!e.Live)
            {
                continue;
            }

            if (now >= e.End)
            {
                e.Live = false;
                continue;
            }

            active++;
            if (Hushed && EmoteKinds.IsLight(e.Kind) && e.Priority < Answer)
            {
                continue;
            }

            if (Anchor(e) is { } at && view.HasPoint(at))
            {
                Keep(i, at);
            }
        }

        Active = active;
        Pick();
        _markerAt = null;
        if (_villagers?.SelectedId is { } selected && Anchors?.TryVillagerHead(selected, out var head) == true)
        {
            _markerAt = head;
        }
    }

    public override void _Draw()
    {
        var scale = _map.ArtScale;
        var bob = _clock is null ? 0 : (int)(_clock.Now * 1.5) % 2;
        if (_markerAt is { } head && _marker is { } marker)
        {
            // The arrow's tip (source row 10) one art pixel above the head.
            marker.Draw(this, Snap(head - new Vector2(marker.Size.X / 2, 11 + bob) * scale), scale, Colors.White);
        }

        for (var i = 0; i < ShownCount; i++)
        {
            var e = _pool[_shown[i]];
            var sprite = _sprites[e.Kind];
            var lift = 1 + (e.OnHouse ? 0 : bob) + (!e.OnHouse && e.Target == _villagers?.SelectedId ? 6 : 0);
            sprite.Draw(this, Snap(_shownAt[i] - new Vector2(sprite.Size.X / 2, sprite.Size.Y + lift) * scale), scale, Colors.White);
        }
    }

    private void Add(EmoteKind kind, int target, bool onHouse, float? hours, int? from = null, int boost = 0)
    {
        var now = _clock?.Now ?? 0;
        var priority = EmoteKinds.Priority(kind) + boost;
        var slot = Find(target, onHouse);
        if (slot >= 0 && _pool[slot].Priority > priority)
        {
            return; // something more important is already over them
        }

        if (slot < 0)
        {
            slot = FreeOrWeakest(priority);
            if (slot < 0)
            {
                Dropped++;
                return;
            }
        }

        if (!_pool[slot].Live)
        {
            Active++;
            Peak = Math.Max(Peak, Active);
        }

        _pool[slot] = new Emote
        {
            Kind = kind, Target = target, OnHouse = onHouse, From = from, Priority = priority, Start = now,
            End = now + (hours ?? EmoteKinds.Hours(kind)), Live = true,
        };
    }

    private int Find(int target, bool onHouse)
    {
        for (var i = 0; i < _pool.Length; i++)
        {
            if (_pool[i].Live && _pool[i].Target == target && _pool[i].OnHouse == onHouse)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>A free slot, else the lowest-priority oldest balloon if it is not more important than the new one, else -1.</summary>
    private int FreeOrWeakest(int priority)
    {
        var weakest = -1;
        for (var i = 0; i < _pool.Length; i++)
        {
            if (!_pool[i].Live)
            {
                return i;
            }

            if (weakest < 0 || Ranks(_pool[i], _pool[weakest]))
            {
                weakest = i;
            }
        }

        return weakest >= 0 && _pool[weakest].Priority <= priority ? weakest : -1;
    }

    /// <summary>Inserts pool slot <paramref name="index"/> into this frame's best candidates, best first.</summary>
    private void Keep(int index, Vector2 at)
    {
        var e = _pool[index];
        var position = _candidateCount;
        while (position > 0 && Ranks(_pool[_candidates[position - 1]], e))
        {
            position--;
        }

        if (position >= _candidates.Length)
        {
            return; // more than enough better balloons already
        }

        var last = Math.Min(_candidateCount, _candidates.Length - 1);
        for (var k = last; k > position; k--)
        {
            _candidates[k] = _candidates[k - 1];
            _candidateAt[k] = _candidateAt[k - 1];
        }

        _candidates[position] = index;
        _candidateAt[position] = at;
        _candidateCount = Math.Min(_candidateCount + 1, _candidates.Length);
    }

    /// <summary>Best first, each candidate is drawn unless it would overlap one already chosen, until the budget is full.</summary>
    private void Pick()
    {
        ShownCount = 0;
        var alerts = 0;
        var near = _map.TileSize * 0.9f;
        for (var c = 0; c < _candidateCount && ShownCount < _shown.Length; c++)
        {
            var at = _candidateAt[c];
            var alert = _pool[_candidates[c]].Kind == EmoteKind.Alert;
            var free = !alert || alerts < MaxAlerts;
            for (var k = 0; k < ShownCount && free; k++)
            {
                free = Mathf.Abs(_shownAt[k].X - at.X) >= near || Mathf.Abs(_shownAt[k].Y - at.Y) >= near;
            }

            if (free)
            {
                alerts += alert ? 1 : 0;
                _shown[ShownCount] = _candidates[c];
                _shownAt[ShownCount++] = at;
            }
        }
    }

    /// <summary>True when <paramref name="b"/> outranks <paramref name="a"/>: higher priority, or as high and newer.</summary>
    private static bool Ranks(in Emote a, in Emote b) => b.Priority > a.Priority || (b.Priority == a.Priority && b.Start > a.Start);

    private Vector2? Anchor(in Emote e)
    {
        if (Anchors is null)
        {
            return null;
        }

        if (e.OnHouse)
        {
            return Anchors.TryHouseTop(e.Target, out var top) ? top : null;
        }

        if (!Anchors.TryVillagerHead(e.Target, out var head))
        {
            return null;
        }

        if (e.From is not { } from)
        {
            return head;
        }

        return Anchors.TryVillagerHead(from, out var start) ? start.Lerp(head, (float)Mathf.Clamp((_clock!.Now - e.Start) / (e.End - e.Start), 0, 1)) : null;
    }

    private Vector2 Snap(Vector2 world) => (world / _map.ArtScale).Round() * _map.ArtScale;
}
