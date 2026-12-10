using Godot;

namespace StopPlayingGod;

/// <summary>
/// A one-shot effect in progress – a Smite, a Bless or an Inspire – started at a game hour and lasting
/// <see cref="Hours"/> game hours (D93), so it runs 4× faster at 4× and stands still while paused.
/// </summary>
public struct FxBurst
{
    public FxBurstKind Kind;

    public Vector2 At;

    /// <summary>Area radius in world pixels (Bless, Inspire).</summary>
    public float Radius;

    public double Start;

    public float Hours;
}
