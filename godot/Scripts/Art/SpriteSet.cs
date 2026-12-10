using Godot;

namespace StopPlayingGod;

/// <summary>
/// The picture behind one catalog key: a single 16 px tile, or several tiles composed into one thing (a 2 × 2 house,
/// the chapel, a stockpile). Kept as pieces instead of a baked image so it works with the headless renderer too.
/// Sizes and offsets are in source pixels; callers scale to world units with <see cref="TileMapping.ArtScale"/>.
/// </summary>
public sealed class SpriteSet(Vector2 size, IReadOnlyList<SpritePiece> pieces)
{
    public Vector2 Size { get; } = size;

    public IReadOnlyList<SpritePiece> Pieces { get; } = pieces;

    /// <summary>True for a plain one-tile sprite (what a <c>TileMapLayer</c> cell can show).</summary>
    public bool IsSingleTile => Pieces.Count == 1 && Pieces[0].Offset == Vector2.Zero && Pieces[0].Scale == 1 && Pieces[0].Region.Size == Size;

    /// <summary>Draws every piece with its top-left corner at <paramref name="topLeft"/>, <paramref name="scale"/> units per source pixel.</summary>
    public void Draw(CanvasItem canvas, Vector2 topLeft, float scale, Color modulate)
    {
        for (var i = 0; i < Pieces.Count; i++)
        {
            var piece = Pieces[i];
            canvas.DrawTextureRectRegion(piece.Texture, new Rect2(topLeft + (piece.Offset * scale), piece.Region.Size * scale * piece.Scale), piece.Region, modulate);
        }
    }
}
