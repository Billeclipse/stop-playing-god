namespace StopPlayingGod;

/// <summary>What a particle looks like – which generated effect tile it draws and whether it glows (D93).</summary>
public enum FxLook
{
    /// <summary>Fire on a burning house (glows, flickers between two frames).</summary>
    Flame,

    /// <summary>Thin smoke from a fire or a smouldering ruin.</summary>
    SmokeSmall,

    /// <summary>The puff when a house burns down.</summary>
    SmokeBig,

    /// <summary>A golden Bless sparkle falling (glows, twinkles).</summary>
    Sparkle,

    /// <summary>A pale Inspire mote rising (glows).</summary>
    Mote,

    /// <summary>Dust where the lightning struck.</summary>
    Dust,

    /// <summary>A spark from the strike or a riot torch (glows).</summary>
    Ember,
}
