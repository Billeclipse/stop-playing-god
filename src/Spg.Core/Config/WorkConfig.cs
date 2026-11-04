namespace Spg.Core.Config;

/// <summary>Food economy and construction rates.</summary>
public sealed record WorkConfig
{
    public required double FoodPerMeal { get; init; }

    public required double ChildMealFactor { get; init; }

    public required double HungerReliefPerMeal { get; init; }

    public required double GatherPerHour { get; init; }

    /// <summary>
    /// Harvest swings with the seasons: gathering yields ×(1 ± amplitude) over the year. This is what makes food
    /// dip every winter instead of piling up.
    /// </summary>
    public required double HarvestSeasonAmplitude { get; init; }

    /// <summary>Fraction of the stockpile that rots each day; stops food from piling up forever.</summary>
    public required double FoodSpoilagePerDay { get; init; }

    public required double ElderEfficiency { get; init; }

    /// <summary>Children this old help in the fields (at <see cref="ChildEfficiency"/>), never build.</summary>
    public required double ChildWorkAgeYears { get; init; }

    public required double ChildEfficiency { get; init; }

    public required double BuildPerHour { get; init; }

    /// <summary>Work-hours (at efficiency 1) needed to finish one house.</summary>
    public required double HouseCost { get; init; }

    /// <summary>
    /// How many people a house is for. Rehousing never sends anyone into a house past this, and workers build while
    /// any house is over it (births can still overfill a house: capacity is a rule for moving, not for being born).
    /// </summary>
    public required int HouseCapacity { get; init; }

    /// <summary>Share of workers that build (vs gather) while a house is needed and food is fine.</summary>
    public required double BuilderShare { get; init; }

    /// <summary>At most this many villagers build at once: housing grows linearly while people multiply.</summary>
    public required int MaxBuilders { get; init; }

    /// <summary>Food per villager below which everybody gathers instead of building.</summary>
    public required double MinFoodPerCapitaToBuild { get; init; }

    public required double SocialiseHappinessPerHour { get; init; }

    public required double EatHappiness { get; init; }

    public required double ReproduceHappiness { get; init; }
}
