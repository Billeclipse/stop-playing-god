namespace Spg.Core.Config;

/// <summary>What happens when a grudge meets its target. A fight costs energy and happiness, never health.</summary>
public sealed record QuarrelConfig
{
    /// <summary>Chance of a quarrel each time the town looks who is together and the two are close by.</summary>
    public required double ChancePerMeeting { get; init; }

    public required double HappinessLoss { get; init; }

    /// <summary>It becomes a fight if either is at least this greedy…</summary>
    public required double FightMinGreed { get; init; }

    /// <summary>…and the town's chaos is at least this.</summary>
    public required double FightMinChaos { get; init; }

    public required double FightHappinessLoss { get; init; }

    public required double FightEnergyLoss { get; init; }
}
