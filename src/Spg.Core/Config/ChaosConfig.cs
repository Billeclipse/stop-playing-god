namespace Spg.Core.Config;

/// <summary>
/// How chaos is computed (crowding, hunger, recent law breaks, unhappiness) and what it unleashes.
/// Chaos drifts toward its target so it feels like a tide, not a flicker.
/// </summary>
public sealed record ChaosConfig
{
    public required double DriftPerHour { get; init; }

    public required double CrowdingWeight { get; init; }

    public required double HungerComfort { get; init; }

    public required double HungerWeight { get; init; }

    public required double LawBreakWeight { get; init; }

    public required double LawBreakDecayPerHour { get; init; }

    public required double HappinessComfort { get; init; }

    public required double UnhappinessWeight { get; init; }

    /// <summary>Ascending levels that fire <c>ChaosThresholdCrossed</c>.</summary>
    public required IReadOnlyList<double> Thresholds { get; init; }

    /// <summary>At this level the town is "lost" (the run continues; the Verdict notices).</summary>
    public required double LostLevel { get; init; }

    public required ChaosEventConfig Riot { get; init; }

    public required ChaosEventConfig Fire { get; init; }

    public required ChaosEventConfig Defiance { get; init; }
}
