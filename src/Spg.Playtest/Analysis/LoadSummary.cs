namespace Spg.Playtest.Analysis;

/// <summary>
/// How busy the rail was: the share of real time with 0, 1, 2 or 3 cards open from <see cref="FromMinute"/> on (the
/// opening has no cards by design), and the busiest real minute by cards raised.
/// </summary>
/// <param name="Shares">Share of the counted time with 0, 1, 2, 3 (or more) cards open.</param>
/// <param name="BusiestMinute">0-based real minute with the most cards shown, or null with no cards.</param>
public sealed record LoadSummary(double FromMinute, double CountedSeconds, double[] Shares, int? BusiestMinute, int BusiestRaised,
    int BusiestAnswered, int BusiestTimedOut);
