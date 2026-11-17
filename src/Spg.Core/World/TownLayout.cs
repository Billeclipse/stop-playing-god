using Spg.Core.Config;
using Spg.Core.Model;
using Spg.Core.Randomness;

namespace Spg.Core.World;

/// <summary>
/// Pure geometry of the town: where the stockpile, temple, plaza, fields and house plots are. No state, so it
/// can be shared freely; the presentation layer uses the same answers to draw the map.
/// </summary>
public sealed class TownLayout
{
    private readonly LayoutConfig _layout;
    private readonly List<TilePos> _housePlots;

    /// <summary>Creates the layout and precomputes the house plot order.</summary>
    public TownLayout(LayoutConfig layout)
    {
        _layout = layout;
        Centre = new TilePos(layout.Width / 2, layout.Height / 2);
        _housePlots = ComputeHousePlots();
    }

    public int Width => _layout.Width;

    public int Height => _layout.Height;

    public int FieldBandWidth => _layout.FieldBandWidth;

    public TilePos Centre { get; }

    public TilePos Stockpile => Centre;

    public TilePos Temple => Centre with { Y = Centre.Y - 2 };

    public TilePos Plaza => Centre with { Y = Centre.Y + 2 };

    /// <summary>House plots ordered from the centre outward. Plot N is used for the N-th house ever built.</summary>
    public IReadOnlyList<TilePos> HousePlots => _housePlots;

    /// <summary>Plot for the house with the given 0-based build index (reuses the last ring if the map fills up).</summary>
    public TilePos HousePlot(int index) => _housePlots[Math.Min(index, _housePlots.Count - 1)];

    /// <summary>
    /// The plot closest to the centre that no house (or construction site) uses – burned-down plots are rebuilt,
    /// and houses never stack once the map's plots run out (null means the valley is full).
    /// </summary>
    public TilePos? FreePlot(TownState state)
    {
        var taken = new HashSet<TilePos>(state.Houses.Select(h => h.Tile));
        if (state.Construction is { } site)
        {
            taken.Add(site.Tile);
        }

        foreach (var plot in _housePlots)
        {
            if (!taken.Contains(plot))
            {
                return plot;
            }
        }

        return null;
    }

    public bool IsField(TilePos tile) => tile.X < _layout.FieldBandWidth || tile.X >= _layout.Width - _layout.FieldBandWidth;

    /// <summary>A random tile inside one of the two field bands.</summary>
    public TilePos RandomFieldTile(IRandom random)
    {
        var x = random.NextInt(_layout.FieldBandWidth);
        if (random.Chance(0.5))
        {
            x = _layout.Width - 1 - x;
        }

        return new TilePos(x, random.NextInt(_layout.Height));
    }

    /// <summary>A tile near <paramref name="point"/>, so crowds spread out a little.</summary>
    public TilePos Near(TilePos point, IRandom random)
    {
        var s = _layout.GatheringSpread;
        return Clamp(new TilePos(point.X + random.RangeInclusive(-s, s), point.Y + random.RangeInclusive(-s, s)));
    }

    public TilePos Clamp(TilePos tile) =>
        new(Math.Clamp(tile.X, 0, _layout.Width - 1), Math.Clamp(tile.Y, 0, _layout.Height - 1));

    private List<TilePos> ComputeHousePlots()
    {
        var spacing = Math.Max(1, _layout.HouseSpacing);
        var plots = new List<TilePos>();
        for (var y = spacing / 2; y < _layout.Height; y += spacing)
        {
            for (var x = spacing / 2; x < _layout.Width; x += spacing)
            {
                var tile = new TilePos(x, y);
                if (IsField(tile) || Chebyshev(tile, Centre) <= _layout.CentreRadius)
                {
                    continue;
                }

                plots.Add(tile);
            }
        }

        if (plots.Count == 0)
        {
            plots.Add(Centre);
        }

        // Closest to the centre first; ties broken by position so the order is stable.
        return plots
            .OrderBy(p => Euclid2(p, Centre))
            .ThenBy(p => p.Y)
            .ThenBy(p => p.X)
            .ToList();
    }

    private static int Chebyshev(TilePos a, TilePos b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    private static int Euclid2(TilePos a, TilePos b) => ((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y));
}
