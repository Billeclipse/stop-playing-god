using Godot;
using Spg.Core;
using Spg.Core.Model;
using Spg.Core.World;

namespace StopPlayingGod;

/// <summary>
/// Thin lines from the selected villager to their ties: green friends, red grudges. Close family, often a dozen people,
/// gets a short gold bar underfoot instead: as lines they buried the friends (design-v0.3 B7).
/// Who they lead to is read from Core only after a tick or a new selection; each frame only draws. People indoors are
/// where their house is, so their line ends at the door.
/// </summary>
public sealed partial class TieLines : Node2D
{
    private readonly List<(int Id, Color Colour)> _lines = new();
    private readonly List<int> _family = new();
    private VillagersLayer _villagers = null!;
    private Simulation _sim = null!;
    private float _artScale = 1;
    private int? _shownId;
    private long _shownTick = -1;

    /// <summary>The lines of the current selection: whom they lead to and in which colour (for the SmokeTest).</summary>
    public IReadOnlyList<(int Id, Color Colour)> Lines => _lines;

    /// <summary>The close relatives marked with a gold bar (for the SmokeTest).</summary>
    public IReadOnlyList<int> Family => _family;

    public void Bind(Simulation sim, VillagersLayer villagers, TileMapping map)
    {
        _sim = sim;
        _villagers = villagers;
        _artScale = map.ArtScale;
        _shownId = null;
        _shownTick = -1;
        _lines.Clear();
        _family.Clear();
    }

    public override void _Process(double delta)
    {
        var id = _villagers.SelectedId;
        if (id is null && _shownId is null)
        {
            return;
        }

        if (id != _shownId || _sim.State.Tick != _shownTick)
        {
            _shownId = id;
            _shownTick = _sim.State.Tick;
            Collect();
        }

        QueueRedraw(); // everyone keeps walking between ticks
    }

    public override void _Draw()
    {
        if (_shownId is not { } id || At(id) is not { } from)
        {
            return;
        }

        // Family first, so a friend's line is never under a relative's mark. Those indoors share one mark on their house.
        foreach (var relative in _family)
        {
            if (_villagers.BodyOf(relative) is not null && _villagers.PositionOf(relative) is { } feet)
            {
                Mark(feet + new Vector2(0, _artScale), 5);
            }
            else if (_villagers.PositionOf(relative) is { } door)
            {
                Mark(door + new Vector2(0, _artScale * 2), 7);
            }
        }

        foreach (var (other, colour) in _lines)
        {
            if (At(other) is { } to)
            {
                DrawLine(from, to, Palette.TieEdge, _artScale * 2.5f);
                DrawLine(from, to, colour, _artScale * 1.25f);
                DrawCircle(to, _artScale * 1.5f, colour);
            }
        }
    }

    /// <summary>A short gold bar under a relative's feet or at their door.</summary>
    private void Mark(Vector2 at, float halfWidth)
    {
        var half = new Vector2(halfWidth * _artScale, 0);
        var edge = new Vector2(_artScale, 0);
        DrawLine(at - half - edge, at + half + edge, Palette.TieMarkEdge, _artScale * 4);
        DrawLine(at - half, at + half, Palette.TieFamily, _artScale * 2);
    }

    private Vector2? At(int id) => _villagers.BodyOf(id) ?? _villagers.PositionOf(id);

    private void Collect()
    {
        _lines.Clear();
        _family.Clear();
        if (_sim.Context.FindVillager(_shownId) is not { } v)
        {
            return;
        }

        foreach (var other in _sim.State.Villagers)
        {
            if (other.Id != v.Id && FamilyRules.AreKin(v, other))
            {
                _family.Add(other.Id);
            }
        }

        foreach (var tie in v.Ties)
        {
            _lines.Add((tie.OtherId, tie.Kind == TieKind.Friend ? Palette.TieFriend : Palette.TieGrudge));
        }
    }
}
