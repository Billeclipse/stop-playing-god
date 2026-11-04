namespace Spg.Core.Judgment;

/// <summary>Fairness: rules kept consistently score higher than rules changed constantly or reversed.</summary>
public sealed record FairnessConfig
{
    public required double Weight { get; init; }

    public required string RuleChangeKind { get; init; }

    public required double BestChangesPerYear { get; init; }

    public required double WorstChangesPerYear { get; init; }

    /// <summary>Changing the same rule again within this fraction of an in-game year counts as a reversal.</summary>
    public required double FlipFlopYears { get; init; }

    /// <summary>Each reversal counts as this many extra changes.</summary>
    public required double FlipFlopWeight { get; init; }

    public required double MinYears { get; init; }

    public required double NoRulesScore { get; init; }

    public required string NoRulesText { get; init; }

    public required string SteadyText { get; init; }

    public required string FickleText { get; init; }

    public required string FlipFlopText { get; init; }
}
