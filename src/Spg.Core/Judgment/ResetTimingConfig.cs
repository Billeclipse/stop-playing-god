namespace Spg.Core.Judgment;

/// <summary>Timing of the end: ending it at peak chaos is judged differently from wiping out a happy town.</summary>
public sealed record ResetTimingConfig
{
    public required double Weight { get; init; }

    /// <summary>Metric that is 1 if the player chose to end the run, 0 otherwise.</summary>
    public required string EndedByChoiceMetric { get; init; }

    public required string ChaosMetric { get; init; }

    public required string SufferingYearsMetric { get; init; }

    public required double BestChaos { get; init; }

    public required double WorstChaos { get; init; }

    public required double SufferingPenaltyPerYear { get; init; }

    /// <summary>
    /// A Reset below this chaos is always a Lose, whatever the other criteria say: wiping out a town that was still at
    /// peace is the cardinal sin. 0 turns the rule off.
    /// </summary>
    public required double ForceLoseBelowChaos { get; init; }

    /// <summary>
    /// Score when the run ended without the player choosing (the town died out), before
    /// <see cref="SufferingPenaltyPerYear"/> for the years it was left lost.
    /// </summary>
    public required double NotChosenScore { get; init; }

    public required string NotChosenText { get; init; }

    /// <summary>Chaos at or above which <see cref="LateText"/> ("only when all was lost") is used.</summary>
    public required double LateTextMinChaos { get; init; }

    public required string LateText { get; init; }

    /// <summary>For a positive timing score below <see cref="LateTextMinChaos"/>: the town was falling apart, not lost.</summary>
    public required string MidText { get; init; }

    public required string EarlyText { get; init; }

    public required string SufferingText { get; init; }
}
