namespace Spg.Core.Judgment;

/// <summary>
/// Restraint: fewer interventions per in-game year score higher. The texts pick the wording by how many acts there
/// were (not only by the rate), and name the dominant kind of act, so 45 smitings never read as "the town ran itself".
/// </summary>
public sealed record RestraintConfig
{
    public required double Weight { get; init; }

    public required IReadOnlyList<string> InterventionKinds { get; init; }

    /// <summary>Kinds whose records in one decision count as one act (decrees); every other act counts on its own.</summary>
    public required IReadOnlyList<string> MergedKinds { get; init; }

    public required double BestPerYear { get; init; }

    public required double WorstPerYear { get; init; }

    public required double MinYears { get; init; }

    /// <summary>At most this many acts may still be described as "the town mostly ran itself".</summary>
    public required int LowMaxCount { get; init; }

    /// <summary>Share of all acts one kind must exceed before the reason names it ("most often by smiting").</summary>
    public required double DominantShare { get; init; }

    /// <summary>How each intervention kind is named in reasons, e.g. "Smite" → "smiting".</summary>
    public required IReadOnlyDictionary<string, string> KindPhrases { get; init; }

    /// <summary>Inserted as {mostly}; gets {phrase}. Empty when no kind dominates.</summary>
    public required string DominantText { get; init; }

    public required string NoneText { get; init; }

    public required string LowText { get; init; }

    public required string MidText { get; init; }

    public required string HighText { get; init; }
}
