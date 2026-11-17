namespace Spg.Core.Config;

/// <summary>House fires: from <see cref="MinChaos"/>, a daily chance that a house burns; its residents become homeless.</summary>
public sealed record FireConfig
{
    public required double MinChaos { get; init; }

    public required double DailyChance { get; init; }

    /// <summary>Happiness lost by the residents.</summary>
    public required double HappinessLoss { get; init; }

    /// <summary>Per-resident chance to die in the fire.</summary>
    public required double DeathChance { get; init; }

    /// <summary>Fraction of the stockpile lost.</summary>
    public required double FoodLoss { get; init; }
}
