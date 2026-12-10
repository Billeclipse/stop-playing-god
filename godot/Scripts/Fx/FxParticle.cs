using Godot;

namespace StopPlayingGod;

/// <summary>
/// One particle of the effect pool, in world pixels and GAME HOURS (D93): it lives <see cref="MaxLife"/> in-game hours,
/// so it freezes while paused and is gone sooner at 4×. A plain struct in a fixed array – nothing is allocated while
/// effects play. <see cref="Owner"/> ties it to what made it (a burning plot), so it can be ended with it.
/// </summary>
public struct FxParticle
{
    public Vector2 Position;

    /// <summary>World pixels per game hour.</summary>
    public Vector2 Velocity;

    /// <summary>Game hours left (≤ 0 = free slot).</summary>
    public float Life;

    public float MaxLife;

    public FxLook Look;

    /// <summary>Who made it: a plot key for fire and smoke, <see cref="FxPool.NoOwner"/> otherwise.</summary>
    public int Owner;
}
