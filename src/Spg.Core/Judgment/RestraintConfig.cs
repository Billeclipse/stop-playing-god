namespace Spg.Core.Judgment;

/// <summary>Restraint: fewer interventions per in-game year score higher.</summary>
public sealed record RestraintConfig
{
    public required double Weight { get; init; }

    public required IReadOnlyList<string> InterventionKinds { get; init; }

    public required double BestPerYear { get; init; }

    public required double WorstPerYear { get; init; }

    public required double MinYears { get; init; }

    public required string LowText { get; init; }

    public required string HighText { get; init; }
}
