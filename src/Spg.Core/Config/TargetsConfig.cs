namespace Spg.Core.Config;

/// <summary>
/// Balance goals the tests and SimRunner check against (e.g. "an untouched town passes 100 people within 45 years",
/// "chaos passes 75 within 12–19 real minutes at 1x", "a second house within 3.9 minutes", "a lost town is gone 3–4.7
/// minutes later"). Keeping them in config means a re-balance updates goal and
/// numbers together.
/// </summary>
public sealed record TargetsConfig
{
    public required int GrowthPopulation { get; init; }

    public required int GrowthWithinYears { get; init; }

    /// <summary>
    /// Ticks per real second at 1x speed. The presentation's default speed; lives here because the spiral target
    /// is expressed in real minutes and SimRunner/tests must convert ticks to minutes the same way Godot does.
    /// </summary>
    public required double TicksPerSecondAt1x { get; init; }

    /// <summary>Chaos level that counts as "the town has spiralled out of control".</summary>
    public required double SpiralChaos { get; init; }

    public required double SpiralMinMinutes { get; init; }

    public required double SpiralMaxMinutes { get; init; }

    /// <summary>The founders' second house stands within this many real minutes at 1x (the opening must move).</summary>
    public required double SecondHouseMaxMinutes { get; init; }

    /// <summary>A town left alone after it was lost has died out no sooner than this many real minutes at 1x later…</summary>
    public required double CollapseMinMinutes { get; init; }

    /// <summary>…and no later than this.</summary>
    public required double CollapseMaxMinutes { get; init; }

    /// <summary>Real seconds a card takes a human in the pressure model (read the claim, check the facts, click).</summary>
    public required double PressureLatencySeconds { get; init; }

    /// <summary>Pressure targets are measured from this real minute at Normal (before it the town is too small to ask much).</summary>
    public required double PressureFromMinute { get; init; }

    /// <summary>Share of demands the latency player misses over a run at Normal: at least this…</summary>
    public required double PressureNormalMissMin { get; init; }

    /// <summary>…and at most this.</summary>
    public required double PressureNormalMissMax { get; init; }

    /// <summary>Missed share among the demands of the busiest real minute at Normal: at least this.</summary>
    public required double PressureBusiestMinuteMissMin { get; init; }

    /// <summary>Missed share at Fast: at least this (speed is risk).</summary>
    public required double PressureFastMissMin { get; init; }

    /// <summary>Share of time with at least one card open at Normal, from <see cref="PressureFromMinute"/>.</summary>
    public required double PressureOpenShareMin { get; init; }

    /// <summary>Median friends per grown-up at year 30, all seeds pooled: between this…</summary>
    public required double SocialMedianFriendsMin { get; init; }

    /// <summary>…and this.</summary>
    public required double SocialMedianFriendsMax { get; init; }

    /// <summary>Share of grown-ups without a single friend: between this…</summary>
    public required double SocialLonersMin { get; init; }

    /// <summary>…and this.</summary>
    public required double SocialLonersMax { get; init; }

    /// <summary>Share of grown-ups with as many friends as anyone can have: between this…</summary>
    public required double SocialHubsMin { get; init; }

    /// <summary>…and this.</summary>
    public required double SocialHubsMax { get; init; }

    /// <summary>What everything v0.3 adds (ties, mourning, tales, grudges, feelings, deaths) may cost per game day in a town of 500.</summary>
    public required double SocialMaxMsPerDay { get; init; }

    /// <summary>Smiting the most connected grown-up costs the town at least this many times the faith of smiting the least connected.</summary>
    public required double RippleMinRatio { get; init; }

    /// <summary>Share of cards with a Right answer that the scripted fact-checker gets right: at least this.</summary>
    public required double FactCheckerRightMin { get; init; }

    /// <summary>The same for the scripted player who always punishes: at most this.</summary>
    public required double AlwaysHarshRightMax { get; init; }

    /// <summary>Share of the thefts someone set out for that a shared meal may prevent.</summary>
    public required double CharityMaxTheftsPrevented { get; init; }

    /// <summary>Share of social cards after year 20, all laws on: between this…</summary>
    public required double SocialCardsMin { get; init; }

    /// <summary>…and this.</summary>
    public required double SocialCardsMax { get; init; }

    /// <summary>Each social card kind appears in at least this share of the seeds.</summary>
    public required double CardKindMinSeeds { get; init; }

    /// <summary>Share of the prophets' claims that are true: between this…</summary>
    public required double ProphetTrueMin { get; init; }

    /// <summary>…and this.</summary>
    public required double ProphetTrueMax { get; init; }
}
