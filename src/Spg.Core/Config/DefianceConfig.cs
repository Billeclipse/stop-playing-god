namespace Spg.Core.Config;

/// <summary>Mass defiance: from <see cref="MinChaos"/>, a daily chance that everybody breaks laws far more often for a while.</summary>
public sealed record DefianceConfig
{
    public required double MinChaos { get; init; }

    public required double DailyChance { get; init; }

    public required double DurationHours { get; init; }

    /// <summary>Multiplies every break chance while defiance lasts.</summary>
    public required double BreakChanceMultiplier { get; init; }
}
