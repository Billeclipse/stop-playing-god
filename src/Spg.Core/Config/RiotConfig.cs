namespace Spg.Core.Config;

/// <summary>Riots: from <see cref="MinChaos"/>, a daily chance that everyone's happiness crashes, some die and food is lost.</summary>
public sealed record RiotConfig
{
    public required double MinChaos { get; init; }

    public required double DailyChance { get; init; }

    public required double HappinessLoss { get; init; }

    /// <summary>Per-adult chance to die in the riot.</summary>
    public required double DeathChance { get; init; }

    /// <summary>Fraction of the stockpile lost.</summary>
    public required double FoodLoss { get; init; }
}
