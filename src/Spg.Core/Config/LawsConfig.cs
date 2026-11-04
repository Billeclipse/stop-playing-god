namespace Spg.Core.Config;

/// <summary>Numbers behind the laws and the behaviours they regulate (stealing, worship…).</summary>
public sealed record LawsConfig
{
    /// <summary>A thief eats this many meals' worth of food at once.</summary>
    public required double StealMealMultiplier { get; init; }

    public required double WorshipFaithGain { get; init; }

    public required double WorshipHappiness { get; init; }
}
