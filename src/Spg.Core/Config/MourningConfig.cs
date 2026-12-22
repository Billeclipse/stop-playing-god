namespace Spg.Core.Config;

/// <summary>What a death does to those left behind. Several losses add up, but never past <see cref="Close"/>.</summary>
public sealed record MourningConfig
{
    /// <summary>A partner or a child died. Also the cap for several losses at once.</summary>
    public required GriefWeightConfig Close { get; init; }

    /// <summary>A parent or a friend died.</summary>
    public required GriefWeightConfig Light { get; init; }

    /// <summary>Hours each mourner kneels at the temple, once.</summary>
    public required int TempleVisitHours { get; init; }
}
