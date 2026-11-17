namespace Spg.Core.Config;

/// <summary>
/// Strangers at the gate (docs/design-v0.2.md §2.3 #3): a few adults ask to settle. Welcoming them is kind and feeds
/// the spiral; turning them away may bring them back as raiders; the right answer depends on the room left.
/// </summary>
public sealed record StrangersConfig
{
    /// <summary>Relative chance that a due demand is strangers, among the kinds someone could raise.</summary>
    public required double Weight { get; init; }

    public required double OpenYears { get; init; }

    /// <summary>Nobody comes to a village smaller than this.</summary>
    public required int MinPopulation { get; init; }

    /// <summary>At most once in this many years.</summary>
    public required double CooldownYears { get; init; }

    public required int MinCount { get; init; }

    public required int MaxCount { get; init; }

    /// <summary>"Room for them": at least this many free house plots…</summary>
    public required int RoomMinPlots { get; init; }

    /// <summary>…and at least this much food a head in the stockpile.</summary>
    public required double RoomMinFoodPerHead { get; init; }

    /// <summary>Left to itself, a town whose average greed is below this lets half of them in; a greedier one none.</summary>
    public required double TownWelcomesBelowGreed { get; init; }

    /// <summary>Chance that strangers who were turned away come back as raiders.</summary>
    public required double RaidChance { get; init; }

    public required double RaidAfterYears { get; init; }

    /// <summary>Share of the stockpile raiders carry off.</summary>
    public required double RaidFoodLoss { get; init; }

    /// <summary>Chance that a raid sets off a riot.</summary>
    public required double RaidRiotChance { get; init; }

    /// <summary>Card claim (<c>{count}</c>).</summary>
    public required string Title { get; init; }

    public required IReadOnlyList<string> Speech { get; init; }

    public required string WelcomeLabel { get; init; }

    public required string TurnAwayLabel { get; init; }

    public required string TownLabel { get; init; }

    /// <summary>Feed lines (<c>{count}</c>).</summary>
    public required string WelcomedText { get; init; }

    public required string TurnedAwayText { get; init; }

    public required string TownHalfText { get; init; }

    public required string TownNoneText { get; init; }

    public required string RaidText { get; init; }
}
