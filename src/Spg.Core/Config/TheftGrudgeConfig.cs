namespace Spg.Core.Config;

/// <summary>Who takes a theft to heart (docs/design-v0.3.md §B5 #4, D111): honest witnesses, by chance.</summary>
public sealed record TheftGrudgeConfig
{
    /// <summary>Honest = greed at most this.</summary>
    public required double HonestMaxGreed { get; init; }

    /// <summary>Chance that an honest witness takes a grudge against a first-time thief on a full stomach.</summary>
    public required double Chance { get; init; }

    /// <summary>The chance is multiplied by this when the thief is a repeat offender…</summary>
    public required double RepeatFactor { get; init; }

    /// <summary>…meaning at least this many law breaks within a year…</summary>
    public required int RepeatBreaks { get; init; }

    /// <summary>…and by this when the witness or a friend of theirs is hungry.</summary>
    public required double HungryFactor { get; init; }

    /// <summary>A friend of the thief takes no grudge; the friendship loses this much strength instead.</summary>
    public required double FriendStrain { get; init; }
}
