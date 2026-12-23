namespace Spg.Core.Config;

/// <summary>Friends grow alike (docs/design-v0.3.md §B5 #6): obedience, faith and greed drift toward the friends' average.</summary>
public sealed record InfluenceConfig
{
    /// <summary>Share of the gap to the friends' average that is closed over <see cref="Years"/>. 0 turns influence off.</summary>
    public required double GapShare { get; init; }

    public required double Years { get; init; }
}
