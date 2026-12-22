using Godot;
using Spg.Core;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// The town's people as Tiny Dungeon sprites (D92): bodies by stage and sex, hair and clothes recoloured per villager by
/// a palette-swap shader, facing their walk, a 2-frame bob while moving, a prop for what they do (pitchfork, hammer,
/// loaf), kneeling at worship, jitter in a riot, a 1 px outline when selected / hovered and a red outline flash when they
/// break a law. People asleep at home are inside (not drawn). Drawn in batches by <see cref="VillagerRow"/>s (one per
/// tile row) inside the y-sorted world node, so houses and trees hide the people behind them; the crowd cap
/// (<see cref="Crowds"/>) keeps at most N per tile. The law-break flash and the riot last GAME hours
/// (<see cref="GameClock"/>, D93); the "!" and the selection marker are <see cref="EmoteLayer"/>'s, anchored on the heads
/// this layer reports for drawn people only (<see cref="TryHead"/>). Also answers "who is under the mouse?".
/// Presentation only – Core decides where people go.
/// </summary>
public sealed partial class VillagersLayer : Node2D
{
    /// <summary>Walking speed at 1x, in tiles per real second (scaled by the game speed).</summary>
    private const float WalkTilesPerSecond = 3f;

    /// <summary>Long trips (to the fields) still arrive within this many in-game hours.</summary>
    private const float ArriveWithinHours = 4f;

    /// <summary>Game hours the red law-break outline blinks (the "!" balloon lasts as long).</summary>
    public const float LawFlashHours = 12;

    /// <summary>Game hours the people a riot caught jostle (and stay angry).</summary>
    public const float RiotHours = 16;

    /// <summary>Rows above the valley and below it that people can stand on (in front of the bottom buildings).</summary>
    private const int RowMargin = 2;

    private static readonly Vector2[] OutlineOffsets = [new(-1, 0), new(1, 0), new(0, -1), new(0, 1)];

    private readonly Dictionary<int, Walker> _walkers = new();
    private readonly List<Walker> _drawOrder = new();
    private readonly List<Walker> _byId = new();
    private readonly HashSet<int> _alive = new();
    private readonly HashSet<int> _praying = new();
    private readonly HashSet<TilePos> _covered = new();
    private readonly List<int> _gone = new();
    private readonly List<VillagerRow> _rows = new();
    private readonly Comparison<Walker> _byY = (a, b) => a.Position.Y.CompareTo(b.Position.Y);
    private readonly Func<Walker, bool> _visible;
    private TileMapping _map = new(32);
    private VillagerArt? _art;
    private GameClock? _clock;
    private Crowds _crowds = new(6);
    private int _rowMin;
    private int? _selectedId;
    private double _time;

    public VillagersLayer() => _visible = IsVisible;

    public int? SelectedId => _selectedId;

    /// <summary>Villager under the mouse (set by <see cref="Main"/>), drawn with a faint outline.</summary>
    public int? HoveredId { get; set; }

    /// <summary>Current game speed multiplier (0 = paused); walking and animation follow it.</summary>
    public float TimeScale { get; set; } = 1;

    /// <summary>In-game hours per real second at 1x (to convert "arrive within N hours" into seconds).</summary>
    public float HoursPerSecondAt1x { get; set; } = 2;

    public Crowds Crowds => _crowds;

    /// <summary>Every walker, oldest first (ids rise, so this is id order).</summary>
    public IReadOnlyList<Walker> All => _drawOrder;

    public VillagerArt? Sprites => _art;

    /// <summary>The row canvas items (the SmokeTest checks they sit in the y-sorted node and carry the shader).</summary>
    public IReadOnlyList<VillagerRow> Rows => _rows;

    /// <summary>
    /// True while this villager has an open prayer. They are drawn even when indoors, and <see cref="PrayerLights"/>
    /// puts a light over them.
    /// </summary>
    public bool IsPraying(int id) => _praying.Contains(id);

    /// <summary>A new world: drops every walker; rows go into <paramref name="sorted"/> (made once, then reused).</summary>
    public void Reset(TileMapping map, VillagerArt art, Node2D sorted, int valleyHeight, GameClock clock)
    {
        _map = map;
        _art = art;
        _clock = clock;
        _crowds = new Crowds(art.CrowdCap);
        _walkers.Clear();
        _drawOrder.Clear();
        _byId.Clear();
        _selectedId = null;
        HoveredId = null;
        _rowMin = -RowMargin;
        var needed = valleyHeight + (2 * RowMargin) + 1;
        while (_rows.Count < needed)
        {
            var row = new VillagerRow { Name = $"People{_rows.Count}" };
            row.Attach(this, art.Material);
            sorted.AddChild(row);
            _rows.Add(row);
        }

        for (var i = 0; i < _rows.Count; i++)
        {
            _rows[i].Position = new Vector2(0, ((_rowMin + i) * map.TileSize) + 0.5f);
            _rows[i].Clear();
            _rows[i].QueueRedraw();
        }
    }

    public void Sync(Simulation sim)
    {
        _praying.Clear();
        foreach (var demand in sim.State.Demands.Open)
        {
            if (demand.SubjectId is { } subject)
            {
                _praying.Add(subject);
            }
        }

        // Tiles a building sprite covers: people there stand on the tile in front of it, so they are not drawn behind it.
        _covered.Clear();
        foreach (var house in sim.State.Houses)
        {
            _covered.Add(house.Tile);
        }

        if (sim.State.Construction is { } site)
        {
            _covered.Add(site.Tile);
        }

        _covered.Add(sim.Layout.Temple);
        _covered.Add(sim.Layout.Stockpile);

        _alive.Clear();
        _byId.Clear();
        foreach (var v in sim.State.Villagers)
        {
            _alive.Add(v.Id);
            var spot = _covered.Contains(v.Tile) ? new TilePos(v.Tile.X, v.Tile.Y + 1) : v.Tile;
            var jitter = _map.Jitter(v.Id);
            var target = _map.Centre(spot) + new Vector2(jitter.X, (jitter.Y * 0.8f) + (_map.TileSize * 0.15f));
            if (!_walkers.TryGetValue(v.Id, out var w))
            {
                w = new Walker
                {
                    Id = v.Id, Position = target, Target = target, Sex = v.Sex,
                    Hair = VillagerArt.HairFor(v.Id), Clothes = VillagerArt.ClothesFor(v.Id),
                };
                _walkers[v.Id] = w;
                _drawOrder.Add(w);
            }

            w.Target = target;
            w.HomeId = v.HomeId;
            w.Activity = v.Activity;
            w.Stage = v.Stage;
            _byId.Add(w);
        }

        if (_walkers.Count != _alive.Count)
        {
            _gone.Clear();
            foreach (var id in _walkers.Keys)
            {
                if (!_alive.Contains(id))
                {
                    _gone.Add(id);
                }
            }

            foreach (var id in _gone)
            {
                _drawOrder.Remove(_walkers[id]);
                _walkers.Remove(id);
                if (_selectedId == id)
                {
                    _selectedId = null;
                }
            }
        }

    }

    public Vector2? PositionOf(int id) => _walkers.TryGetValue(id, out var w) ? w.Position : null;

    /// <summary>The walker for <paramref name="id"/> (the SmokeTest reads spots and the hidden flag).</summary>
    public Walker? WalkerOf(int? id) => id is { } i && _walkers.TryGetValue(i, out var w) ? w : null;

    public void FlashLawBroken(int id)
    {
        if (_walkers.TryGetValue(id, out var w))
        {
            w.LawFlash = LawFlashHours;
        }
    }

    /// <summary>Ends every law-break flash (the screenshot tool keeps one flash in its shot).</summary>
    public void ClearLawFlashes()
    {
        foreach (var w in _drawOrder)
        {
            w.LawFlash = 0;
        }
    }

    /// <summary>People within <paramref name="radius"/> of <paramref name="centre"/> jostle for <see cref="RiotHours"/> game hours (a riot).</summary>
    public void Riot(Vector2 centre, float radius)
    {
        var r2 = radius * radius;
        foreach (var w in _drawOrder)
        {
            if (w.Position.DistanceSquaredTo(centre) <= r2)
            {
                w.Riot = RiotHours;
            }
        }
    }

    /// <summary>The drawn villager nearest to <paramref name="localPoint"/> within <paramref name="radius"/>.</summary>
    public int? HitTest(Vector2 localPoint, float radius)
    {
        int? best = null;
        var bestDistance = radius * radius;
        foreach (var w in _drawOrder)
        {
            if (!IsDrawn(w))
            {
                continue;
            }

            // Aim at the body, not the feet.
            var d = BodyCentre(w).DistanceSquaredTo(localPoint);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = w.Id;
            }
        }

        return best;
    }

    /// <summary>
    /// A click: on a capped tile it cycles through everyone standing there (drawn or not); elsewhere it selects the
    /// drawn villager nearest the point (or clears the selection).
    /// </summary>
    public int? SelectAt(Vector2 localPoint, float radius)
    {
        if (CappedTileAt(localPoint) is { } tile)
        {
            _selectedId = _crowds.Next(tile, _selectedId, _visible);
            return _selectedId;
        }

        _selectedId = HitTest(localPoint, radius);
        return _selectedId;
    }

    /// <summary>The capped tile a click at <paramref name="localPoint"/> means: the tile itself or the one below (bodies stand above their feet).</summary>
    public Vector2I? CappedTileAt(Vector2 localPoint)
    {
        var at = _map.TileAt(localPoint);
        var below = _map.TileAt(localPoint + new Vector2(0, _map.TileSize * 0.6f));
        foreach (var t in (ReadOnlySpan<TilePos>)[at, below])
        {
            var tile = new Vector2I(t.X, t.Y);
            if (_crowds.IsCapped(tile))
            {
                return tile;
            }
        }

        return null;
    }

    /// <summary>"k of n" for the selected villager when they stand in a capped crowd (the inspector's line).</summary>
    public (int K, int N)? SelectedInCrowd() =>
        WalkerOf(_selectedId) is { } w ? _crowds.PositionOf(w, _visible) : null;

    /// <summary>Everyone the cycle visits on <paramref name="tile"/>, in id order (for the SmokeTest).</summary>
    public IReadOnlyList<Walker> PeopleOn(Vector2I tile) => _crowds.Here(tile, _visible);

    public void Select(int? id) => _selectedId = id;

    /// <summary>Where a click on this villager's body lands (world pixels), or null if they are not drawn.</summary>
    public Vector2? BodyOf(int id) => _walkers.TryGetValue(id, out var w) && IsDrawn(w) ? BodyCentre(w) : null;

    /// <summary>Drawn height in world pixels (children are smaller).</summary>
    public float DrawnHeight(int id) => _walkers.TryGetValue(id, out var w) ? Height(w) : 0;

    /// <summary>The outline the villager gets this frame (selected, hovered, law-break flash), or null.</summary>
    public VillagerArt.Mode? OutlineOf(int id) => _walkers.TryGetValue(id, out var w) ? OutlineMode(w) : null;

    /// <summary>Is this villager drawn this frame (outdoors and not hidden by the crowd cap)?</summary>
    public bool IsDrawn(int id) => _walkers.TryGetValue(id, out var w) && IsDrawn(w);

    /// <summary>The top of a drawn villager's head (where balloons and the marker go); false if they are not drawn.</summary>
    public bool TryHead(int id, out Vector2 head)
    {
        if (_walkers.TryGetValue(id, out var w) && IsDrawn(w))
        {
            head = w.Position - new Vector2(0, Height(w) - (w.Activity is Activity.Worship or Activity.Mourn && !w.Moving ? 3 * _map.ArtScale : 0));
            return true;
        }

        head = default;
        return false;
    }

    public override void _Process(double delta)
    {
        var d = (float)delta;
        var scaled = d * TimeScale;
        var hours = _clock?.Delta ?? 0;
        _time += scaled;
        var baseSpeed = WalkTilesPerSecond * _map.TileSize * TimeScale;
        var catchUpSeconds = ArriveWithinHours / Mathf.Max(0.01f, HoursPerSecondAt1x * TimeScale);

        foreach (var w in _drawOrder)
        {
            var toTarget = w.Target - w.Position;
            var distance = toTarget.Length();
            // Still on the way while paused: walking (no prop, not counted by the crowd cap), just frozen mid-step.
            w.Moving = distance > 0.5f;
            if (w.Moving && TimeScale > 0)
            {
                var speed = Mathf.Max(baseSpeed, distance / catchUpSeconds);
                var step = Mathf.Min(distance, speed * d);
                w.Position += toTarget / distance * step;
                w.WalkPhase += scaled * 12;
                if (Mathf.Abs(toTarget.X) > 0.5f)
                {
                    w.Facing = toTarget.X > 0 ? 1 : -1;
                }
            }

            // Sleeping (or courting) at home and arrived: they are inside the house.
            w.Indoors = !w.Moving && w.Activity is Activity.Sleep or Activity.Reproduce;
            w.LawFlash = Mathf.Max(0, w.LawFlash - hours);
            w.Riot = Mathf.Max(0, w.Riot - hours);
        }

        // The cap counts people by the tile their feet are on now, walking or not (a paused crowd of walkers is capped too).
        foreach (var w in _byId)
        {
            var t = _map.TileAt(w.Position);
            w.Spot = new Vector2I(t.X, t.Y);
        }

        _crowds.Regroup(_byId);

        _crowds.Update(_visible, _selectedId, _map.TileSize);
        FillRows();
    }

    /// <summary>Draws one villager on <paramref name="canvas"/> (a row whose origin is <paramref name="origin"/>).</summary>
    public void Paint(CanvasItem canvas, Walker w, Vector2 origin)
    {
        var art = _art!;
        var (body, kind) = art.Body(w.Stage, w.Sex, w.Id);
        var piece = body.Pieces[0];
        var scale = _map.ArtScale * (w.Stage == LifeStage.Child ? art.ChildScale : 1);
        var feet = w.Position - origin;
        var lift = 0f;
        if (w.Moving)
        {
            lift = (int)(w.WalkPhase / Mathf.Pi) % 2 == 0 ? 0 : 1; // two-frame bob
        }
        else if (w.Activity is Activity.Worship or Activity.Mourn)
        {
            lift = -3; // kneeling: lower and still
        }

        if (w.Riot > 0)
        {
            feet += new Vector2(Mathf.Sin((float)(_time * 37) + w.Id), Mathf.Cos((float)(_time * 29) + w.Id)) * _map.ArtScale;
        }

        canvas.DrawSetTransform(feet, 0, new Vector2(w.Facing * scale, scale));
        var size = body.Size;
        var rect = new Rect2(-size.X / 2, -size.Y - lift, size.X, size.Y);
        var outline = OutlineMode(w);
        if (outline is { } mode)
        {
            var code = VillagerArt.Encode(0, 0, 0, mode);
            foreach (var o in OutlineOffsets)
            {
                canvas.DrawTextureRectRegion(piece.Texture, new Rect2(rect.Position + o, rect.Size), piece.Region, code);
            }
        }

        canvas.DrawTextureRectRegion(piece.Texture, rect, piece.Region, VillagerArt.Encode(w.Hair, w.Clothes, kind, VillagerArt.Mode.Recolour));
        if (!w.Moving && art.Prop(w.Activity) is { } prop)
        {
            // A half-size prop in the hand on the side they face; the hammer swings.
            var swing = w.Activity == Activity.Build ? Mathf.Round(Mathf.Sin((float)_time * 9) * 1.5f) : 0;
            var p = prop.Pieces[0];
            canvas.DrawTextureRectRegion(p.Texture, new Rect2(3, -10 - lift + swing, 8, 8), p.Region, VillagerArt.Encode(0, 0, 0, VillagerArt.Mode.Plain));
        }
    }

    private void FillRows()
    {
        foreach (var row in _rows)
        {
            row.Clear();
        }

        var size = _map.TileSize;
        foreach (var w in _drawOrder)
        {
            if (!IsDrawn(w))
            {
                continue;
            }

            var index = Math.Clamp((int)Mathf.Floor(w.Position.Y / size) - _rowMin, 0, _rows.Count - 1);
            _rows[index].Add(w);
        }

        foreach (var row in _rows)
        {
            row.Sort(_byY);
            row.QueueRedraw();
        }
    }

    /// <summary>Would be drawn if the crowd cap allowed it: outdoors, or praying, or selected.</summary>
    private bool IsVisible(Walker w) => !w.Indoors || w.Id == _selectedId || _praying.Contains(w.Id);

    /// <summary>Drawn this frame: visible and not hidden by the crowd cap.</summary>
    public bool IsDrawn(Walker w) => IsVisible(w) && !w.Hidden;

    private VillagerArt.Mode? OutlineMode(Walker w)
    {
        if (w.LawFlash > 0 && (int)(w.LawFlash / 1.2f) % 2 == 0)
        {
            return VillagerArt.Mode.LawBreak;
        }

        return w.Id == _selectedId ? VillagerArt.Mode.Selected : w.Id == HoveredId ? VillagerArt.Mode.Hover : null;
    }

    /// <summary>Drawn height in world pixels (children are smaller).</summary>
    private float Height(Walker w) =>
        _map.TileSize * (w.Stage == LifeStage.Child ? _art?.ChildScale ?? 1 : 1);

    private Vector2 BodyCentre(Walker w) => w.Position - new Vector2(0, Height(w) * 0.45f);
}
