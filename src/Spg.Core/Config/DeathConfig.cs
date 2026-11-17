namespace Spg.Core.Config;

/// <summary>Natural causes of death.</summary>
public sealed record DeathConfig
{
    /// <summary>
    /// Chance per year that an elder dies of old age on reaching the elder age; rolled once a day as the equivalent
    /// daily chance, so lifespans in years don't depend on how many days a year has.
    /// </summary>
    public required double OldAgeChancePerYear { get; init; }

    /// <summary>How much <see cref="OldAgeChancePerYear"/> grows for every year past the elder age.</summary>
    public required double OldAgeChanceIncreasePerYear { get; init; }

    public required double MaxAgeYears { get; init; }

    public required double StarvationHoursToDeath { get; init; }
}
