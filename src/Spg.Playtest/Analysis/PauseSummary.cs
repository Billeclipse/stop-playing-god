namespace Spg.Playtest.Analysis;

/// <summary>What the pause was used for: how often and how long, whether a card was open, and which commands bounced off it.</summary>
/// <param name="ShareWithCard">Share of pauses that began with at least one card open (null without pauses).</param>
/// <param name="RejectedWhilePaused">Commands Core refused while paused, by command type ("BlessCommand" → 2).</param>
public sealed record PauseSummary(int Count, double TotalSeconds, double? MedianSeconds, double? ShareWithCard,
    IReadOnlyList<KeyValuePair<string, int>> RejectedWhilePaused);
