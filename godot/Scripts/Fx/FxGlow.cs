using Godot;

namespace StopPlayingGod;

/// <summary>
/// The light half of the effects (flames, bolts, sparkles, the beam, torches, glows), drawn in the map's overlay
/// <c>CanvasLayer</c>, which follows the camera but sits above the night tint and the lost-town look (D93): fire glows at
/// night instead of darkening. Draws nothing itself – <see cref="FxLayer.PaintGlow"/> does.
/// </summary>
public sealed partial class FxGlow : Node2D
{
    public FxLayer? Effects { get; set; }

    public override void _Draw() => Effects?.PaintGlow(this);
}
