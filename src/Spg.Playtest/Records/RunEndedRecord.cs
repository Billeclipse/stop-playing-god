namespace Spg.Playtest.Records;

/// <summary>
/// The run is over: by THE RESET, because the town died out, or because the player quit mid-run. The Verdict fields are
/// null for a quit (there is none); for the others the host writes them only once the Verdict exists.
/// </summary>
public sealed record RunEndedRecord : PlaytestRecord
{
    /// <summary>"reset", "died out" or "quit" (<see cref="PlaytestNames"/>).</summary>
    public required string Reason { get; init; }

    /// <summary>True if the town had been lost (chaos 100) before the end.</summary>
    public required bool TownLost { get; init; }

    public required double RealMinutes { get; init; }

    public required double Years { get; init; }

    public required int PeakPopulation { get; init; }

    public string? Outcome { get; init; }

    public string? Title { get; init; }

    public List<CriterionScore> Criteria { get; init; } = new();
}
