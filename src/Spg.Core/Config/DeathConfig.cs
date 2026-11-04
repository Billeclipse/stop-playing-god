namespace Spg.Core.Config;

/// <summary>Natural causes of death.</summary>
public sealed record DeathConfig
{
    public required double OldAgeBaseDailyChance { get; init; }

    public required double OldAgeDailyChancePerYear { get; init; }

    public required double MaxAgeYears { get; init; }

    public required double StarvationHoursToDeath { get; init; }
}
