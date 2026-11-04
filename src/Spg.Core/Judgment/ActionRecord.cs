namespace Spg.Core.Judgment;

/// <summary>
/// One entry of the <see cref="ActionLog"/>. Deliberately generic (kind/subject/tags/value strings and numbers,
/// no game types) so the same judgment module can judge a completely different game.
/// </summary>
/// <param name="Tick">When it happened.</param>
/// <param name="Source">Player command or world event.</param>
/// <param name="Kind">What happened, e.g. "Smite" or "TownLost". The host game defines the vocabulary.</param>
/// <param name="Subject">Optional thing it concerned, e.g. a law name.</param>
/// <param name="Tags">Optional flags, e.g. "guilty".</param>
/// <param name="Value">Optional number, e.g. chaos level or "enabled = 1".</param>
public sealed record ActionRecord(
    long Tick,
    ActionSource Source,
    string Kind,
    string? Subject = null,
    IReadOnlyList<string>? Tags = null,
    double Value = 0)
{
    public bool HasTag(string tag) => Tags is not null && Tags.Contains(tag);
}
