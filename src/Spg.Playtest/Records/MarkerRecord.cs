namespace Spg.Playtest.Records;

/// <summary>
/// The player pressed a marker key: "good" (good tension), "tooMuch" (too much / unfair) or "bored". Stored with what
/// was on screen then, so the summary can say what the moment looked like.
/// </summary>
public sealed record MarkerRecord : PlaytestRecord
{
    public required string Marker { get; init; }

    /// <summary>The kinds of the cards open at that moment, oldest first.</summary>
    public required List<string> OpenKinds { get; init; }

    public required double Chaos { get; init; }

    public required int Population { get; init; }

    public required double Speed { get; init; }
}
