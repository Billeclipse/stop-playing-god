namespace Spg.Core.Config;

/// <summary>What seeing a stranger killed does to a villager, and for how long.</summary>
public sealed record FearConfig
{
    public required double ObedienceGain { get; init; }

    /// <summary>Years over which it wears off.</summary>
    public required double Years { get; init; }
}
