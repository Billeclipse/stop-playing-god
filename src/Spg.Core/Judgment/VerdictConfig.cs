namespace Spg.Core.Judgment;

/// <summary>All Verdict tuning: thresholds, criterion weights and texts, titles. Loaded from verdict.json.</summary>
public sealed record VerdictConfig
{
    public required double WinThreshold { get; init; }

    public required double LoseThreshold { get; init; }

    public required int MaxReasons { get; init; }

    public required RestraintConfig Restraint { get; init; }

    public required MercyConfig Mercy { get; init; }

    public required FairnessConfig Fairness { get; init; }

    public required WellbeingConfig Wellbeing { get; init; }

    public required ResetTimingConfig Timing { get; init; }

    /// <summary>How the player answered what was asked of them (prayers in this game).</summary>
    public required RequestsConfig Listening { get; init; }

    public required ChoicesConfig Conscience { get; init; }

    /// <summary>What weighed most against the god, and for them.</summary>
    public required ClosingConfig Closing { get; init; }

    public required IReadOnlyList<TitleRule> Titles { get; init; }

    public required string WinTitle { get; init; }

    public required string LoseTitle { get; init; }

    public required string AmbiguousTitle { get; init; }
}
