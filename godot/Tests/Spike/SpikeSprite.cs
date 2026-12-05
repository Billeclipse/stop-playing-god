using Godot;

namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// One picture from a pack: a texture and the region of it to draw. The spike's packs hand these out, so the drawing
/// code never knows how a sheet is laid out (the G1 <c>SpriteCatalog</c> idea in miniature).
/// </summary>
public readonly record struct SpikeSprite(Texture2D Texture, Rect2 Region)
{
    public Vector2 Size => Region.Size;
}
