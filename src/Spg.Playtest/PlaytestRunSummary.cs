using Spg.Playtest.Analysis;
using Spg.Playtest.Records;

namespace Spg.Playtest;

/// <summary>
/// Everything the playtest asks of one run, as numbers (docs/playtest-1a.md): seconds per card, the check loop,
/// why cards timed out, load, pause, speed, markers, echoes, a minute-by-minute table and the end-of-run answers.
/// Built by <see cref="PlaytestAnalyzer"/> from a log only – rendering is <see cref="PlaytestMarkdown"/>'s job.
/// </summary>
public sealed record PlaytestRunSummary
{
    /// <summary>Where the log came from (a file name), for the across-runs table.</summary>
    public required string Source { get; init; }

    public required PlaytestHeader Header { get; init; }

    /// <summary>The run's end, or null when the log stops without one (the game crashed or was killed).</summary>
    public RunEndedRecord? End { get; init; }

    /// <summary>Real minutes covered by the log (from the end record, or the last record).</summary>
    public required double RealMinutes { get; init; }

    /// <summary>Cards shown, by kind (kinds in a fixed order: prayer, trial, strangers, then any others).</summary>
    public required IReadOnlyList<KeyValuePair<string, int>> Shown { get; init; }

    /// <summary>Seconds per answered card, over all cards.</summary>
    public required TimingStats Timing { get; init; }

    public required IReadOnlyList<TimingStats> TimingByKind { get; init; }

    /// <summary>By the speed the card appeared at.</summary>
    public required IReadOnlyList<TimingStats> TimingBySpeed { get; init; }

    /// <summary>The model's prediction for a player this fast, or null when no card was answered.</summary>
    public PlaytestPrediction? Prediction { get; init; }

    public required IReadOnlyList<KindChecks> Checks { get; init; }

    /// <summary>Cards answered within <see cref="PlaytestAnalyzer.QuickSeconds"/> of appearing (no check possible).</summary>
    public required int QuickAnswers { get; init; }

    public required int Answered { get; init; }

    public required IReadOnlyList<KindTimeouts> Timeouts { get; init; }

    public required IReadOnlyList<TimeoutDetail> TimeoutDetails { get; init; }

    public required LoadSummary Load { get; init; }

    public required PauseSummary Pause { get; init; }

    public required IReadOnlyList<SpeedTime> SpeedTimes { get; init; }

    public required IReadOnlyList<MarkerMoment> Markers { get; init; }

    public required IReadOnlyList<EchoMoment> Echoes { get; init; }

    public required IReadOnlyList<MinuteRow> Minutes { get; init; }

    public EndAnswersRecord? Answers { get; init; }
}
