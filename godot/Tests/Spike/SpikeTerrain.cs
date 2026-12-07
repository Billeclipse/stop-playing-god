using Spg.Core.Model;
using Spg.Core.World;

namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// Which tile is what – grass, path, plaza, field, river, forest – worked out once from Core's
/// <see cref="TownLayout"/> and the seed, like the game's <c>TerrainPlan</c> (decor from the seed, never random per frame).
/// The ground and the sorted props both read it.
/// </summary>
public sealed class SpikeTerrain
{
    /// <summary>Tiles of countryside around the valley (the game's TerrainPlan uses more).</summary>
    public const int Border = 10;

    private readonly TownLayout _layout;
    private readonly long _seed;

    public SpikeTerrain(TownLayout layout, long seed, IEnumerable<TilePos> houseAndSiteTiles)
    {
        _layout = layout;
        _seed = seed;
        var centre = layout.Centre;
        TownRadius = 4;
        foreach (var tile in houseAndSiteTiles)
        {
            TownRadius = Math.Max(TownRadius, Math.Max(Math.Abs(tile.X - centre.X), Math.Abs(tile.Y - centre.Y)) + 1);
        }
    }

    public int Width => _layout.Width;

    public int Height => _layout.Height;

    public int TownRadius { get; }

    public TilePos Plaza => _layout.Plaza;

    public int Hash(int x, int y)
    {
        var h = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)_seed * 83492791u);
        h ^= h >> 13;
        h *= 0x5bd1e995;
        return (int)((h ^ (h >> 15)) & 0x7FFFFFFF);
    }

    public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    public bool IsField(int x, int y) => Inside(x, y) && _layout.IsField(new TilePos(x, y));

    /// <summary>A river two tiles wide, wobbling down the countryside beyond the right-hand fields.</summary>
    public int RiverX(int y) => Width + 2 + (int)MathF.Round(MathF.Sin((y * 0.45f) + (_seed % 7)) * 0.9f);

    public bool IsRiver(int x, int y) => x == RiverX(y) || x == RiverX(y) + 1;

    public bool IsForest(int x, int y)
    {
        if (Inside(x, y) || x < -Border || y < -Border || x >= Width + Border || y >= Height + Border)
        {
            return false;
        }

        var rx = RiverX(y);
        if (x >= rx - 1 && x <= rx + 2)
        {
            return false;
        }

        var dx = x < 0 ? -x : x >= Width ? x - Width + 1 : 0;
        var dy = y < 0 ? -y : y >= Height ? y - Height + 1 : 0;
        return Math.Max(dx, dy) >= 2;
    }

    public bool IsPlaza(int x, int y) => Math.Abs(x - Plaza.X) <= 1 && Math.Abs(y - Plaza.Y) <= 1;

    /// <summary>The main road across the valley (field band to field band) and the temple's step down to it.</summary>
    public bool IsPath(int x, int y)
    {
        var c = _layout.Centre;
        return (y == c.Y && x >= _layout.FieldBandWidth && x < Width - _layout.FieldBandWidth) || (x == c.X && y == c.Y - 1);
    }

    /// <summary>
    /// A lone tree (0), rock (1) or nothing (-1) on this tile: scattered in the valley outside the built-up area and
    /// thicker in the countryside, never on fields, paths, the plaza or plots.
    /// </summary>
    public int Decor(int x, int y)
    {
        if (IsField(x, y) || IsRiver(x, y) || IsForest(x, y) || IsPath(x, y) || IsPlaza(x, y) || NearPlot(x, y))
        {
            return -1;
        }

        var c = _layout.Centre;
        if (Inside(x, y) && Math.Max(Math.Abs(x - c.X), Math.Abs(y - c.Y)) <= TownRadius + 1)
        {
            return -1;
        }

        var roll = Hash(x, y) % 100;
        var density = Inside(x, y) ? 12 : 30;
        return roll >= density ? -1 : roll < density * 0.8 ? 0 : 1;
    }

    private bool NearPlot(int x, int y)
    {
        foreach (var plot in _layout.HousePlots)
        {
            if (Math.Abs(plot.X - x) <= 1 && Math.Abs(plot.Y - y) <= 1)
            {
                return true;
            }
        }

        return false;
    }
}
