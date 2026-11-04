namespace Spg.Core.Config;

/// <summary>One kind of chaos event (riot, fire, defiance): when it can happen and how hard it hits.</summary>
public sealed record ChaosEventConfig
{
    public required double MinChaos { get; init; }

    public required double DailyChance { get; init; }

    /// <summary>Happiness lost by everyone (riot) or by residents (fire).</summary>
    public required double HappinessLoss { get; init; }

    /// <summary>Per-villager chance to die in it (riot: everyone; fire: residents).</summary>
    public required double DeathChance { get; init; }

    /// <summary>Fraction of the food stockpile lost.</summary>
    public required double FoodLoss { get; init; }

    /// <summary>Defiance only: how long it lasts and how much it multiplies break chances.</summary>
    public required double DurationDays { get; init; }

    public required double BreakChanceMultiplier { get; init; }
}
