namespace Spg.Core.Config;

/// <summary>
/// How likely one villager is to break one law at one opportunity. Each weight multiplies a 0–1 factor
/// (low obedience, low faith, greed, unhappiness); crowding adds per person above comfort.
/// </summary>
public sealed record LawRuleConfig
{
    public required double BaseChance { get; init; }

    public required double DisobedienceWeight { get; init; }

    public required double FaithlessnessWeight { get; init; }

    public required double GreedWeight { get; init; }

    public required double UnhappinessWeight { get; init; }

    public required double CrowdingWeight { get; init; }
}
