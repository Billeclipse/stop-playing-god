namespace Spg.Core.Judgment;

/// <summary>Wellbeing: average happiness over the run (a metric the host supplies).</summary>
public sealed record WellbeingConfig
{
    public required double Weight { get; init; }

    public required string Metric { get; init; }

    public required double Best { get; init; }

    public required double Worst { get; init; }

    public required string GoodText { get; init; }

    public required string BadText { get; init; }
}
