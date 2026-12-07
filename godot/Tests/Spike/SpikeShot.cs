namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// One screenshot the spike renders: which pack ("tiny"; Ninja and procedural were G0 only), which town (≈ 50 or ≈ 400 people),
/// the window height (720 or 1080, 16:9), fit or integer zoom (in screen pixels per art pixel) and the crowd cap.
/// </summary>
public sealed record SpikeShot(string File, string Pack, int People, int Height, int IntegerZoom, int CrowdCap)
{
    public int Width => Height * 16 / 9;

    /// <summary>The game's stretch factor: the HUD is laid out at 1280 × 720 and scaled to the window.</summary>
    public float UiScale => Height / 720f;
}
