namespace Spg.Core.Judgment;

/// <summary>
/// The judgment delivered after a run: outcome, a title, and the reasons that explain it. Only ever shown after the
/// run – during play the player must not know how they are doing (design pillar 2).
/// </summary>
public sealed record Verdict(
    VerdictOutcome Outcome,
    string Title,
    double Score,
    IReadOnlyList<string> Reasons,
    IReadOnlyList<CriterionResult> Criteria)
{
    /// <summary>What weighed most against the god; for an Ambiguous run, what kept it from being a Win.</summary>
    public string Against { get; init; } = string.Empty;

    /// <summary>What spoke for them.</summary>
    public string For { get; init; } = string.Empty;
}
