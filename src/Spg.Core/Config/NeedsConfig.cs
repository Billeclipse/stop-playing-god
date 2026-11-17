namespace Spg.Core.Config;

/// <summary>How fast needs change per in-game hour and how they feed into happiness.</summary>
public sealed record NeedsConfig
{
    public required double HungerPerHour { get; init; }

    public required double SleepingHungerFactor { get; init; }

    public required double ChildHungerFactor { get; init; }

    public required double EnergyDecayPerHour { get; init; }

    public required double WorkingEnergyDecayPerHour { get; init; }

    public required double SleepEnergyRegenPerHour { get; init; }

    /// <summary>Happiness drifts toward a target computed from conditions at this rate per hour.</summary>
    public required double HappinessDriftPerHour { get; init; }

    public required double BaseHappiness { get; init; }

    public required double HungryThreshold { get; init; }

    public required double HungerUnhappinessPerPoint { get; init; }

    public required double TiredThreshold { get; init; }

    public required double TiredUnhappinessPerPoint { get; init; }

    public required double ComfortablePeoplePerHouse { get; init; }

    /// <summary>Happiness lost per person above comfort in the villager's *own* house (so the first house feels it).</summary>
    public required double CrowdingUnhappinessPerPerson { get; init; }

    /// <summary>Happiness lost per active law, scaled by (1 − obedience): rules chafe, more for the defiant.</summary>
    public required double LawBurdenPerLaw { get; init; }

    /// <summary>Happiness lost per point of town chaos (fear) – the feedback loop that turns trouble into a spiral.</summary>
    public required double ChaosUnhappinessPerPoint { get; init; }

    public required double HomelessUnhappiness { get; init; }

    public required double FaithHappinessBonus { get; init; }
}
