namespace Spg.Core.Config;

/// <summary>
/// Reproduction is the engine of chaos. Each eligible couple tries once a day; the chance is scaled by the
/// couple's fertility trait and (lack of) food.
/// </summary>
public sealed record ReproductionConfig
{
    public required double ChancePerAttempt { get; init; }

    public required double MinFertilityFactor { get; init; }

    public required double MaxFertilityFactor { get; init; }

    public required double FertileMaxAgeYears { get; init; }

    /// <summary>In-game hours a mother rests after a birth before the couple can conceive again.</summary>
    public required double CooldownHours { get; init; }

    /// <summary>Stockpile per villager required to even try (people hold off on children while food is short).</summary>
    public required double MinFoodPerCapita { get; init; }

    /// <summary>Hard safety cap so a runaway town cannot melt the frame rate. Not meant to be reached in play.</summary>
    public required int PopulationCap { get; init; }
}
