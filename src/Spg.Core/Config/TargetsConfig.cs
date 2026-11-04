namespace Spg.Core.Config;

/// <summary>
/// Balance goals the tests and SimRunner check against (e.g. "an untouched town passes 100 people within 40 years").
/// Keeping them in config means a re-balance updates goal and numbers together.
/// </summary>
public sealed record TargetsConfig
{
    public required int GrowthPopulation { get; init; }

    public required int GrowthWithinYears { get; init; }
}
