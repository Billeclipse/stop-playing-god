using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Converts between Core's abstract tiles, world pixels inside the map and screen pixels. The only place that knows the
/// tile size, how big a source art pixel is in the world, and how much ground a building covers – so drawing, hit
/// tests and the camera always agree (D91).
/// </summary>
public sealed class TileMapping(float tileSize, int artTilePixels = 16)
{
    public float TileSize { get; } = tileSize;

    /// <summary>World units per source art pixel (32 / 16 = 2): sprites are drawn at this scale.</summary>
    public float ArtScale { get; } = tileSize / artTilePixels;

    public Vector2 Centre(TilePos tile) => new((tile.X + 0.5f) * TileSize, (tile.Y + 0.5f) * TileSize);

    public Rect2 Rect(TilePos tile, float inset = 0) =>
        new(tile.X * TileSize + inset, tile.Y * TileSize + inset, TileSize - (2 * inset), TileSize - (2 * inset));

    /// <summary>The tile under a world point.</summary>
    public TilePos TileAt(Vector2 world) => new(Mathf.FloorToInt(world.X / TileSize), Mathf.FloorToInt(world.Y / TileSize));

    /// <summary>
    /// The 2 × 2 tiles a house (or its building site, or its ruin) covers: the plot is the bottom-right tile, where the
    /// door is, so the house sits tile-aligned in its 3-tile cell with a one-tile street on the other side (D91).
    /// </summary>
    public static Rect2I HouseFootprint(TilePos plot) => new(plot.X - 1, plot.Y - 1, 2, 2);

    public static bool InHouse(TilePos plot, TilePos tile) => HouseFootprint(plot).HasPoint(new Vector2I(tile.X, tile.Y));

    /// <summary>Top-left of a house's footprint in world pixels.</summary>
    public Vector2 HouseTopLeft(TilePos plot) => new((plot.X - 1) * TileSize, (plot.Y - 1) * TileSize);

    /// <summary>Middle of a house's footprint in world pixels (where its fire burns).</summary>
    public Vector2 HouseCentre(TilePos plot) => new(plot.X * TileSize, plot.Y * TileSize);

    /// <summary>World pixels → screen pixels, through the map viewport's canvas transform and its physical-pixel scale.</summary>
    public static Vector2 WorldToScreen(Vector2 world, Transform2D mapCanvas, Vector2 mapOrigin, float pixelScale) =>
        mapOrigin + ((mapCanvas * world) / pixelScale);

    /// <summary>Screen pixels → world pixels (the inverse of <see cref="WorldToScreen"/>).</summary>
    public static Vector2 ScreenToWorld(Vector2 screen, Transform2D mapCanvas, Vector2 mapOrigin, float pixelScale) =>
        mapCanvas.AffineInverse() * ((screen - mapOrigin) * pixelScale);

    /// <summary>A small stable offset per villager so people on the same tile don't stack exactly.</summary>
    public Vector2 Jitter(int villagerId)
    {
        var h = unchecked((uint)villagerId * 2654435761u);
        var x = ((h & 0xFF) / 255f) - 0.5f;
        var y = (((h >> 8) & 0xFF) / 255f) - 0.5f;
        return new Vector2(x, y * 0.6f) * TileSize * 0.8f;
    }
}
