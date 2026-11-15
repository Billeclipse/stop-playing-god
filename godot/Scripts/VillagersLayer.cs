using Godot;
using Spg.Core;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Draws every villager in one pass (one canvas item, no per-villager nodes): little people who walk at a
/// readable pace toward the tile Core gave them, face where they walk, carry what they are doing, flash red with
/// a "!" when they break a law, and disappear indoors to sleep. Also answers "who is under the mouse?".
/// </summary>
public sealed partial class VillagersLayer : Node2D
{
    /// <summary>Walking speed at 1x, in tiles per real second (scaled by the game speed).</summary>
    private const float WalkTilesPerSecond = 3f;

    /// <summary>Long trips (to the fields) still arrive within this many in-game hours.</summary>
    private const float ArriveWithinHours = 4f;

    private const float LawFlashSeconds = 2.5f;

    private readonly Dictionary<int, Walker> _walkers = new();
    private readonly List<Walker> _drawOrder = new();
    private readonly HashSet<int> _alive = new();
    private readonly HashSet<int> _praying = new();
    private readonly List<int> _gone = new();
    private readonly Comparison<Walker> _byY = (a, b) => a.Position.Y.CompareTo(b.Position.Y);
    private TileMapping _map = new(32);
    private int? _selectedId;
    private double _time;

    public int? SelectedId => _selectedId;

    /// <summary>Villager under the mouse (set by <see cref="Main"/>), drawn highlighted.</summary>
    public int? HoveredId { get; set; }

    /// <summary>Current game speed multiplier (0 = paused); walking and animation follow it.</summary>
    public float TimeScale { get; set; } = 1;

    /// <summary>In-game hours per real second at 1x (to convert "arrive within N hours" into seconds).</summary>
    public float HoursPerSecondAt1x { get; set; } = 2;

    public void Reset(TileMapping map)
    {
        _map = map;
        _walkers.Clear();
        _drawOrder.Clear();
        _selectedId = null;
        HoveredId = null;
        QueueRedraw();
    }

    public void Sync(Simulation sim)
    {
        _praying.Clear();
        foreach (var prayer in sim.State.Petitions)
        {
            _praying.Add(prayer.VillagerId);
        }

        _alive.Clear();
        foreach (var v in sim.State.Villagers)
        {
            _alive.Add(v.Id);
            var target = _map.Centre(v.Tile) + _map.Jitter(v.Id) + new Vector2(0, _map.TileSize * 0.3f);
            if (!_walkers.TryGetValue(v.Id, out var w))
            {
                w = new Walker { Id = v.Id, Position = target, Target = target, Sex = v.Sex };
                _walkers[v.Id] = w;
                _drawOrder.Add(w);
            }

            w.Target = target;
            w.Activity = v.Activity;
            w.Stage = v.Stage;
        }

        if (_walkers.Count == _alive.Count)
        {
            return;
        }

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

    public Vector2? PositionOf(int id) => _walkers.TryGetValue(id, out var w) ? w.Position : null;

    public void FlashLawBroken(int id)
    {
        if (_walkers.TryGetValue(id, out var w))
        {
            w.LawFlash = LawFlashSeconds;
        }
    }

    /// <summary>The visible villager nearest to <paramref name="localPoint"/> within <paramref name="radius"/>.</summary>
    public int? HitTest(Vector2 localPoint, float radius)
    {
        int? best = null;
        var bestDistance = radius * radius;
        foreach (var w in _drawOrder)
        {
            if (w.Indoors)
            {
                continue;
            }

            // Aim at the body, not the feet.
            var d = (w.Position + new Vector2(0, -_map.TileSize * 0.3f)).DistanceSquaredTo(localPoint);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = w.Id;
            }
        }

        return best;
    }

    /// <summary>Selects the villager under <paramref name="localPoint"/> (or clears the selection).</summary>
    public int? SelectAt(Vector2 localPoint, float radius)
    {
        _selectedId = HitTest(localPoint, radius);
        return _selectedId;
    }

    public void Select(int? id) => _selectedId = id;

    public override void _Process(double delta)
    {
        var d = (float)delta;
        var scaled = d * TimeScale;
        _time += scaled;
        var baseSpeed = WalkTilesPerSecond * _map.TileSize * TimeScale;
        var catchUpSeconds = ArriveWithinHours / Mathf.Max(0.01f, HoursPerSecondAt1x * TimeScale);

        foreach (var w in _drawOrder)
        {
            var toTarget = w.Target - w.Position;
            var distance = toTarget.Length();
            if (distance > 0.5f && TimeScale > 0)
            {
                var speed = Mathf.Max(baseSpeed, distance / catchUpSeconds);
                var step = Mathf.Min(distance, speed * d);
                w.Position += toTarget / distance * step;
                w.Moving = true;
                w.WalkPhase += scaled * 12;
                if (Mathf.Abs(toTarget.X) > 0.5f)
                {
                    w.Facing = toTarget.X > 0 ? 1 : -1;
                }
            }
            else
            {
                w.Moving = false;
            }

            // Sleeping (or courting) at home and arrived: they are inside the house.
            w.Indoors = !w.Moving && w.Activity is Activity.Sleep or Activity.Reproduce;
            if (w.LawFlash > 0)
            {
                w.LawFlash = Mathf.Max(0, w.LawFlash - d);
            }
        }

        _drawOrder.Sort(_byY);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var size = _map.TileSize;
        foreach (var w in _drawOrder)
        {
            var praying = _praying.Contains(w.Id);
            if (w.Indoors && w.Id != _selectedId && !praying)
            {
                continue;
            }

            var highlighted = w.Id == _selectedId || w.Id == HoveredId;
            Art.Person(this, w.Position, size, w.Stage, w.Sex, w.Id, w.Facing, w.WalkPhase, w.Moving, w.Activity,
                w.LawFlash / LawFlashSeconds, highlighted, _time);
            if (w.LawFlash > 0)
            {
                Art.LawBrokenIcon(this, w.Position, size, Mathf.Clamp(w.LawFlash, 0, 1));
            }

            if (praying)
            {
                // Whoever has an open prayer carries a small light, so the card's petitioner can be found on the map.
                var above = w.Position + new Vector2(size * 0.26f, -size * 0.62f);
                DrawCircle(above, size * 0.11f, Palette.Panel);
                DrawCircle(above, size * 0.075f, Palette.Ambiguous);
            }

            if (w.Id == _selectedId)
            {
                var tip = w.Position + new Vector2(0, -size * (w.LawFlash > 0 ? 1.05f : 0.72f));
                Art.Triangle(this, tip + new Vector2(-size * 0.09f, -size * 0.12f), tip + new Vector2(size * 0.09f, -size * 0.12f), tip, Palette.Selection);
            }
        }
    }
}
