namespace Spg.Core.Config;

/// <summary>Ringleaders and their cliques (docs/design-v0.3.md §B5 #9): who they are, how defiance moves, when a clique riots.</summary>
public sealed record RingleaderConfig
{
    public required double MaxObedience { get; init; }

    public required int MinFriends { get; init; }

    /// <summary>Daily chance that a ringleader stirs one more friend. 0 turns it off.</summary>
    public required double StirChance { get; init; }

    /// <summary>How long a stirred friend stays defiant (breaks laws <c>chaos.defiance.breakChanceMultiplier</c> as often).</summary>
    public required double DefiantYears { get; init; }

    /// <summary>A ringleader and friends – at least one of them stirred –, this many together in one place out of doors, can start a riot…</summary>
    public required int RiotMinClique { get; init; }

    /// <summary>…in a town at least this restless…</summary>
    public required double RiotMinChaos { get; init; }

    /// <summary>…with this chance each time the town looks who is together.</summary>
    public required double RiotChance { get; init; }
}
