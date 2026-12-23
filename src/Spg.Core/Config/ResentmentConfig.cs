namespace Spg.Core.Config;

/// <summary>What the violent death of someone they loved costs a villager, and for how long.</summary>
public sealed record ResentmentConfig
{
    public required double FaithLoss { get; init; }

    public required double ObedienceLoss { get; init; }

    /// <summary>Years over which it wears off.</summary>
    public required double Years { get; init; }
}
