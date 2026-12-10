using Godot;

namespace StopPlayingGod;

/// <summary>
/// What every effect family shares (D93, split out in D94): the one particle pool, the one random stream, the tile
/// mapping and the game clock, plus the small helpers they all use to spawn and draw. One instance per
/// <see cref="FxLayer"/>; the families call it in a fixed order every frame, so the random stream – and therefore
/// every picture – stays the same as when all of this lived in one class.
/// </summary>
public sealed class FxKit(int poolSize)
{
    /// <summary>The most particles one emitter adds in one frame, however long the frame was.</summary>
    public const int MaxPerEmitterPerFrame = 16;

    private readonly Spg.Core.Randomness.SeededRandom _rng = new(12345);

    public FxPool Pool { get; } = new(poolSize);

    public TileMapping Map { get; set; } = new(32);

    public GameClock? Clock { get; set; }

    /// <summary>How many to spawn this frame for <paramref name="perHour"/> per game hour (random rounding, capped).</summary>
    public int Count(float perHour, float dt) => dt <= 0 ? 0 : Math.Min(MaxPerEmitterPerFrame, (int)((perHour * dt) + _rng.NextDouble()));

    public float Rand(float min, float max) => min + ((float)_rng.NextDouble() * (max - min));

    /// <summary>A sprite centred on <paramref name="at"/>, snapped to the art-pixel grid, at <paramref name="size"/> × art scale.</summary>
    public void DrawCentred(CanvasItem canvas, SpriteSet sprite, Vector2 at, float size, Color modulate)
    {
        var scale = Map.ArtScale;
        var snapped = (at / scale).Round() * scale;
        var piece = sprite.Pieces[0];
        var extent = sprite.Size * scale * size;
        canvas.DrawTextureRectRegion(piece.Texture, new Rect2(snapped - (extent / 2), extent), piece.Region, modulate);
    }

    /// <summary>Fully drawn for the first two thirds of its life, then fading.</summary>
    public static float Fade(in FxParticle p) => Mathf.Clamp(p.Life / p.MaxLife * 3, 0, 1);
}
