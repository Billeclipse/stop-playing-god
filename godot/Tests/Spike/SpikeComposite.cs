using Godot;

namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// A building made of pieces (Tiny Town has no whole-house sprites, only roof and wall tiles). <see cref="Size"/> is
/// the footprint in pixels used to centre or bottom-align it on its tile; pieces may stick out (gravestones).
/// </summary>
public sealed record SpikeComposite(Vector2 Size, IReadOnlyList<SpikePiece> Pieces)
{
    public static SpikeComposite Single(SpikeSprite sprite) => new(sprite.Size, [new SpikePiece(Vector2.Zero, sprite)]);
}
