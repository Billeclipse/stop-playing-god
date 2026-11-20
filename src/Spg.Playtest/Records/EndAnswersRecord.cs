namespace Spg.Playtest.Records;

/// <summary>
/// The player's answers to the end-of-run questions, each 1–5 or null (skipped), plus a one-line note. Saving again
/// replaces the earlier answers.
/// </summary>
public sealed record EndAnswersRecord : PlaytestRecord
{
    /// <summary>"Three cards at once felt: 1 = just stressful … 5 = stressful in a good way".</summary>
    public int? ThreeCards { get; init; }

    /// <summary>"Checking facts in the inspector felt: 1 = busywork … 5 = investigating".</summary>
    public int? Checking { get; init; }

    /// <summary>"When a card timed out I knew why: 1 = never … 5 = always".</summary>
    public int? Timeouts { get; init; }

    public string Note { get; init; } = string.Empty;
}
