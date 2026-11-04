namespace Spg.Core.Config;

/// <summary>
/// Utility-AI weights. Each activity gets a score from the villager's needs; the highest wins.
/// Tuning these changes how the town *feels* without touching code.
/// </summary>
public sealed record DecisionConfig
{
    public required double EatThreshold { get; init; }

    public required double EatWeight { get; init; }

    public required double SleepWeight { get; init; }

    public required double NightSleepBonus { get; init; }

    public required double WakeEnergy { get; init; }

    public required double ContinueSleepBonus { get; init; }

    public required double WorkWeight { get; init; }

    public required double NightWorkFactor { get; init; }

    public required double SocialiseWeight { get; init; }

    public required double SocialiseBase { get; init; }

    /// <summary>Max random noise added to each score, so identical villagers still behave differently.</summary>
    public required double Noise { get; init; }

    /// <summary>Hour of the day at which eligible couples try for a child.</summary>
    public required int ReproduceHour { get; init; }

    /// <summary>Hunger above which a villager will not court (it eats instead).</summary>
    public required double ReproduceMaxHunger { get; init; }
}
