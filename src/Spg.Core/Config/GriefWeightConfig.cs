namespace Spg.Core.Config;

/// <summary>How heavy one kind of loss is.</summary>
public sealed record GriefWeightConfig
{
    /// <summary>Happiness points (0–100 scale) lost at once.</summary>
    public required double HappinessLoss { get; init; }

    /// <summary>Share of their work a mourner doesn't get done while mourning.</summary>
    public required double WorkLoss { get; init; }

    public required double Years { get; init; }
}
