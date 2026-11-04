using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>Converts Core's abstract tiles to pixels inside the world node. The only place that knows tile size.</summary>
public sealed class TileMapping(float tileSize)
{
    public float TileSize { get; } = tileSize;

    public Vector2 Centre(TilePos tile) => new((tile.X + 0.5f) * TileSize, (tile.Y + 0.5f) * TileSize);

    public Rect2 Rect(TilePos tile, float inset = 0) =>
        new(tile.X * TileSize + inset, tile.Y * TileSize + inset, TileSize - (2 * inset), TileSize - (2 * inset));

    /// <summary>A small stable offset per villager so people on the same tile don't stack exactly.</summary>
    public Vector2 Jitter(int villagerId)
    {
        var h = unchecked((uint)villagerId * 2654435761u);
        var x = ((h & 0xFF) / 255f) - 0.5f;
        var y = (((h >> 8) & 0xFF) / 255f) - 0.5f;
        return new Vector2(x, y * 0.6f) * TileSize * 0.8f;
    }
}
