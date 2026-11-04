namespace Spg.Core.Config;

/// <summary>
/// Wanderers who settle in town. Without them the First Two's children would all be siblings with nobody to
/// pair with; wanderers only come while some single adult has no possible partner.
/// </summary>
public sealed record ImmigrationConfig
{
    public required double DailyChance { get; init; }

    public required double MinAgeYears { get; init; }

    public required double MaxAgeYears { get; init; }

    /// <summary>Wanderers stop coming once the town is this big (it no longer needs them).</summary>
    public required int MaxPopulation { get; init; }
}
