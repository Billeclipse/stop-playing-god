using Godot;

namespace StopPlayingGod;

/// <summary>
/// The crowd cap (D90, D92): at most <see cref="Cap"/> people drawn per tile they stand on; the rest are counted, and
/// neighbouring capped tiles (8-neighbourhood) share ONE "+N" badge so the plaza shows "+40", not "+13 +15 +12". Which
/// people are drawn is stable (lowest ids first, the selected villager always). Clicking a capped tile cycles through
/// everyone standing on it. Presentation only: the board and the inspector stay exact.
/// </summary>
public sealed class Crowds
{
    private static readonly Vector2I[] Neighbours =
        [new(-1, -1), new(0, -1), new(1, -1), new(-1, 0), new(1, 0), new(-1, 1), new(0, 1), new(1, 1)];

    private readonly Dictionary<Vector2I, CrowdGroup> _groups = new();
    private readonly List<Vector2I> _capped = new();
    private readonly HashSet<Vector2I> _cappedSet = new();
    private readonly HashSet<Vector2I> _visited = new();
    private readonly Stack<Vector2I> _stack = new();
    private readonly List<CrowdBadge> _badges = new();
    private readonly List<Walker> _here = new();
    private int _cap;

    public Crowds(int cap) => Cap = cap;

    /// <summary>People drawn per tile at most (from the catalog; the SmokeTest lowers it to make crowds on demand).</summary>
    public int Cap
    {
        get => _cap;
        set => _cap = Math.Max(1, value);
    }

    /// <summary>Tiles where the cap hid someone this frame.</summary>
    public IReadOnlyList<Vector2I> CappedTiles => _capped;

    /// <summary>One badge per cluster of capped tiles, as of the last <see cref="Update"/>.</summary>
    public IReadOnlyList<CrowdBadge> Badges => _badges;

    /// <summary>How many people the cap hides in total (last update).</summary>
    public int HiddenCount { get; private set; }

    /// <summary>Re-files every walker under the tile their feet are on (each frame); <paramref name="walkers"/> in id order.</summary>
    public void Regroup(IReadOnlyList<Walker> walkers)
    {
        foreach (var group in _groups.Values)
        {
            group.Members.Clear();
        }

        foreach (var w in walkers)
        {
            if (!_groups.TryGetValue(w.Spot, out var group))
            {
                group = new CrowdGroup();
                _groups[w.Spot] = group;
            }

            group.Members.Add(w);
        }
    }

    /// <summary>
    /// Decides who is drawn this frame and rebuilds the badges. <paramref name="visible"/> says whether a walker would be
    /// drawn at all (not indoors).
    /// </summary>
    public void Update(Func<Walker, bool> visible, int? selectedId, float tileSize)
    {
        _capped.Clear();
        _cappedSet.Clear();
        HiddenCount = 0;
        foreach (var (tile, group) in _groups)
        {
            var arrived = 0;
            var hidden = 0;
            foreach (var w in group.Members)
            {
                w.Hidden = false;
                if (!visible(w))
                {
                    continue;
                }

                arrived++;
                if (arrived > Cap && w.Id != selectedId && w.Spotlight <= 0)
                {
                    w.Hidden = true;
                    hidden++;
                }
            }

            group.Arrived = arrived;
            group.Hidden = hidden;
            HiddenCount += hidden;
            if (hidden > 0)
            {
                _capped.Add(tile);
                _cappedSet.Add(tile);
            }
        }

        BuildBadges(tileSize);
    }

    /// <summary>True when the tile shows more people than the cap allows (so a click there cycles).</summary>
    public bool IsCapped(Vector2I tile) => _groups.TryGetValue(tile, out var g) && g.Arrived > Cap;

    /// <summary>
    /// Everyone standing on <paramref name="tile"/> (drawn or hidden), in id order; the next one after
    /// <paramref name="current"/>, wrapping – or the first if the current selection is not here.
    /// </summary>
    public int? Next(Vector2I tile, int? current, Func<Walker, bool> visible)
    {
        Here(tile, visible);
        if (_here.Count == 0)
        {
            return null;
        }

        var index = _here.FindIndex(w => w.Id == current);
        return _here[(index + 1) % _here.Count].Id;
    }

    /// <summary>"k of n here" for a walker on a capped tile (1-based), or null.</summary>
    public (int K, int N)? PositionOf(Walker w, Func<Walker, bool> visible)
    {
        if (!IsCapped(w.Spot))
        {
            return null;
        }

        Here(w.Spot, visible);
        var index = _here.IndexOf(w);
        return index < 0 ? null : (index + 1, _here.Count);
    }

    /// <summary>Everyone visible on a tile, in id order (the SmokeTest cycles through it).</summary>
    public IReadOnlyList<Walker> Here(Vector2I tile, Func<Walker, bool> visible)
    {
        _here.Clear();
        if (_groups.TryGetValue(tile, out var group))
        {
            foreach (var w in group.Members)
            {
                if (visible(w))
                {
                    _here.Add(w);
                }
            }
        }

        return _here;
    }

    private void BuildBadges(float tileSize)
    {
        _badges.Clear();
        _visited.Clear();
        foreach (var start in _capped)
        {
            if (!_visited.Add(start))
            {
                continue;
            }

            var count = 0;
            var tiles = 0;
            var sumX = 0f;
            var top = int.MaxValue;
            _stack.Push(start);
            while (_stack.Count > 0)
            {
                var tile = _stack.Pop();
                count += _groups[tile].Hidden;
                tiles++;
                sumX += tile.X;
                top = Math.Min(top, tile.Y);
                foreach (var d in Neighbours)
                {
                    var next = tile + d;
                    if (_cappedSet.Contains(next) && _visited.Add(next))
                    {
                        _stack.Push(next);
                    }
                }
            }

            // Centred over the cluster, above its top row of heads.
            _badges.Add(new CrowdBadge(new Vector2(((sumX / tiles) + 0.5f) * tileSize, (top - 0.2f) * tileSize), count));
        }
    }
}
