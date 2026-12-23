using Spg.Core.Model;
using Spg.Core.World;

namespace StopPlayingGod;

/// <summary>
/// Which tile is what – grass, road, plaza, field, river, forest, a lone tree or rock – worked out from Core's
/// <see cref="TownLayout"/> and the world seed only, so a world always looks the same and nothing is random per frame.
/// Buildings never stand on decor: every house plot's cell, the temple, the stockpile and the road stay clear.
/// </summary>
public sealed class TerrainPlan
{
    /// <summary>
    /// Tiles of countryside drawn left and right of the valley, and above and below it: more than the farthest view shows
    /// (<see cref="CameraRig.FarthestValleys"/> valley heights, ~51 tiles, by ~134 on a 21:9 screen), so nobody ever
    /// sees the end of the world; the camera also never zooms or pans past it.
    /// </summary>
    public const int BorderX = 66;

    /// <inheritdoc cref="BorderX" />
    public const int BorderY = 28;

    /// <summary>Tiles of open meadow between the valley and the forest.</summary>
    public const int Meadow = 3;

    private readonly TownLayout _layout;
    private readonly long _seed;
    private readonly HashSet<TilePos> _reserved = new();

    public TerrainPlan(TownLayout layout, long seed)
    {
        _layout = layout;
        _seed = seed;
        foreach (var plot in layout.HousePlots)
        {
            for (var dy = -2; dy <= 1; dy++)
            {
                for (var dx = -2; dx <= 1; dx++)
                {
                    _reserved.Add(new TilePos(plot.X + dx, plot.Y + dy)); // the footprint, its doorstep and a margin
                }
            }
        }

        var temple = layout.Temple;
        for (var dy = -2; dy <= 0; dy++)
        {
            for (var dx = -2; dx <= 2; dx++)
            {
                _reserved.Add(new TilePos(temple.X + dx, temple.Y + dy));
            }
        }

        for (var dx = -1; dx <= 1; dx++)
        {
            _reserved.Add(new TilePos(layout.Stockpile.X + dx, layout.Stockpile.Y));
        }
    }

    public int Width => _layout.Width;

    public int Height => _layout.Height;

    public TilePos Plaza => _layout.Plaza;

    /// <summary>A stable hash per tile and world.</summary>
    public int Hash(int x, int y)
    {
        var h = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663) ^ ((uint)_seed * 83492791u));
        h ^= h >> 13;
        h *= 0x5bd1e995;
        return (int)((h ^ (h >> 15)) & 0x7FFFFFFF);
    }

    public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    public bool IsField(int x, int y) => Inside(x, y) && _layout.IsField(new TilePos(x, y)) && !IsRoad(x, y);

    /// <summary>A river two tiles wide, wobbling down the countryside just beyond the right-hand fields.</summary>
    public int RiverX(int y) => Width + Meadow + (int)MathF.Round(MathF.Sin((y * 0.45f) + (_seed % 7)) * 0.9f);

    public bool IsRiver(int x, int y) => x == RiverX(y) || x == RiverX(y) + 1;

    /// <summary>How many tiles outside the valley (0 inside).</summary>
    public int Depth(int x, int y)
    {
        var dx = x < 0 ? -x : x >= Width ? x - Width + 1 : 0;
        var dy = y < 0 ? -y : y >= Height ? y - Height + 1 : 0;
        return Math.Max(dx, dy);
    }

    /// <summary>Forest outside the meadow, with a clearing along the river and the road.</summary>
    public bool IsForest(int x, int y)
    {
        var rx = RiverX(y);
        return Depth(x, y) > Meadow && (x < rx - 1 || x > rx + 2) && !(x < 0 && Math.Abs(y - _layout.Centre.Y) <= 1) && !IsGate(x, y);
    }

    /// <summary>
    /// Closed canopy: the forest from its second row on, bulging irregularly into the first; the forest's first row
    /// elsewhere is loose single trees with gaps.
    /// </summary>
    public bool IsCanopy(int x, int y) => IsForest(x, y) && (Depth(x, y) > Meadow + 1 || Hash(x, y) % 100 < 40);

    public bool IsPlaza(int x, int y) => Math.Abs(x - Plaza.X) <= 1 && Math.Abs(y - Plaza.Y) <= 1;

    /// <summary>The road from the right-hand fields through the valley and out into the forest on the left, and the temple's step down to it.</summary>
    public bool IsRoad(int x, int y)
    {
        var c = _layout.Centre;
        return (y == c.Y && x < Width - _layout.FieldBandWidth) || (x == c.X && y == c.Y - 1);
    }

    /// <summary>The clearing beside the road on the left where strangers wait: trees there would hide them.</summary>
    private bool IsGate(int x, int y) => x < 0 && x >= -Meadow - 2 && Math.Abs(y - _layout.Centre.Y) <= 2;

    /// <summary>True where a building, the road, the plaza or a field is (or will be): no decor there.</summary>
    public bool IsBusy(int x, int y) =>
        IsField(x, y) || IsRiver(x, y) || IsPlaza(x, y) || IsRoad(x, y) || IsGate(x, y) || _reserved.Contains(new TilePos(x, y));
}
