namespace Spg.Core.Config;

/// <summary>Who shares a meal, and with whom (docs/design-v0.3.md §B5 #7).</summary>
public sealed record CharityConfig
{
    /// <summary>Faith a giver has at least.</summary>
    public required double MinFaith { get; init; }

    public required double MaxGreed { get; init; }

    /// <summary>A giver is less hungry than this. 0 turns charity off.</summary>
    public required double MaxOwnHunger { get; init; }

    /// <summary>A friend or housemate is fed from this hunger on.</summary>
    public required double MinHunger { get; init; }
}
