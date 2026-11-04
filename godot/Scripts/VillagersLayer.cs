using Godot;
using Spg.Core;

namespace StopPlayingGod;

/// <summary>
/// Keeps one <see cref="VillagerDot"/> per living villager in sync with Core state, and answers "who is under
/// the mouse?" for selection.
/// </summary>
public sealed partial class VillagersLayer : Node2D
{
    private readonly Dictionary<int, VillagerDot> _dots = new();
    private readonly HashSet<int> _alive = new();
    private readonly List<int> _gone = new();
    private TileMapping _map = new(20);
    private int? _selectedId;

    public int? SelectedId => _selectedId;

    public void Reset(TileMapping map)
    {
        _map = map;
        foreach (var dot in _dots.Values)
        {
            dot.QueueFree();
        }

        _dots.Clear();
        _selectedId = null;
    }

    public void Sync(Simulation sim)
    {
        _alive.Clear();
        foreach (var v in sim.State.Villagers)
        {
            _alive.Add(v.Id);
            var target = _map.Centre(v.Tile) + _map.Jitter(v.Id);
            if (!_dots.TryGetValue(v.Id, out var dot))
            {
                dot = new VillagerDot { Name = $"V{v.Id}" };
                dot.Init(v, target, _map.TileSize * 0.22f);
                AddChild(dot);
                _dots[v.Id] = dot;
            }
            else
            {
                dot.UpdateFrom(v, target);
            }

            dot.Selected = v.Id == _selectedId;
        }

        if (_dots.Count == _alive.Count)
        {
            return;
        }

        _gone.Clear();
        foreach (var id in _dots.Keys)
        {
            if (!_alive.Contains(id))
            {
                _gone.Add(id);
            }
        }

        foreach (var id in _gone)
        {
            _dots[id].QueueFree();
            _dots.Remove(id);
            if (_selectedId == id)
            {
                _selectedId = null;
            }
        }
    }

    public VillagerDot? Dot(int id) => _dots.GetValueOrDefault(id);

    public override void _Process(double delta)
    {
        var d = (float)delta;
        foreach (var dot in _dots.Values)
        {
            dot.Advance(d);
        }
    }

    /// <summary>Selects the dot nearest to <paramref name="localPoint"/> (within a small radius), or clears selection.</summary>
    public int? SelectAt(Vector2 localPoint)
    {
        VillagerDot? best = null;
        var bestDistance = _map.TileSize * _map.TileSize;
        foreach (var dot in _dots.Values)
        {
            var d = dot.Position.DistanceSquaredTo(localPoint);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = dot;
            }
        }

        _selectedId = best?.VillagerId;
        foreach (var dot in _dots.Values)
        {
            dot.Selected = dot.VillagerId == _selectedId;
        }

        return _selectedId;
    }

    public void Select(int? id)
    {
        _selectedId = id;
        foreach (var dot in _dots.Values)
        {
            dot.Selected = dot.VillagerId == id;
        }
    }
}
