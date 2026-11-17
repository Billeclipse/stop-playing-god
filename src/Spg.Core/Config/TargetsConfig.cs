namespace Spg.Core.Config;

/// <summary>
/// Balance goals the tests and SimRunner check against (e.g. "an untouched town passes 100 people within 45 years",
/// "chaos passes 75 within 8–12 real minutes at 1x", "a second house within 2.5 minutes", "a lost town is gone 2–3
/// minutes later"). Keeping them in config means a re-balance updates goal and
/// numbers together.
/// </summary>
public sealed record TargetsConfig
{
    public required int GrowthPopulation { get; init; }

    public required int GrowthWithinYears { get; init; }

    /// <summary>
    /// Ticks per real second at 1x speed. The presentation's default speed; lives here because the spiral target
    /// is expressed in real minutes and SimRunner/tests must convert ticks to minutes the same way Godot does.
    /// </summary>
    public required double TicksPerSecondAt1x { get; init; }

    /// <summary>Chaos level that counts as "the town has spiralled out of control".</summary>
    public required double SpiralChaos { get; init; }

    public required double SpiralMinMinutes { get; init; }

    public required double SpiralMaxMinutes { get; init; }

    /// <summary>The founders' second house stands within this many real minutes at 1x (the opening must move).</summary>
    public required double SecondHouseMaxMinutes { get; init; }

    /// <summary>A town left alone after it was lost has died out no sooner than this many real minutes at 1x later…</summary>
    public required double CollapseMinMinutes { get; init; }

    /// <summary>…and no later than this.</summary>
    public required double CollapseMaxMinutes { get; init; }
}
