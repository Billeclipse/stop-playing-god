using Spg.Core.Model;

namespace Spg.Core.Config;

/// <summary>
/// Prayers: who counts as in real need, and what granting or ignoring does to the household. When a prayer comes is
/// the demand cadence's business (<see cref="DemandsConfig"/>).
/// </summary>
public sealed record PetitionsConfig
{
    /// <summary>Relative chance that a due demand is a prayer, among the kinds someone could raise.</summary>
    public required double Weight { get; init; }

    /// <summary>How long a prayer waits for an answer before it lapses.</summary>
    public required double OpenYears { get; init; }

    /// <summary>Chance that a prayer is a whim when both a need and a whim could be raised.</summary>
    public required double WhimChance { get; init; }

    /// <summary>Villagers at least this greedy pray for a house although theirs is not crowded.</summary>
    public required double HouseWhimMinGreed { get; init; }

    /// <summary>Divine Power a granted house costs.</summary>
    public required double HouseCost { get; init; }

    /// <summary>A food prayer is a need when the petitioner is at least this hungry.</summary>
    public required double FoodNeedMinHunger { get; init; }

    /// <summary>Villagers at least this greedy pray for food they do not need.</summary>
    public required double FoodWhimMinGreed { get; init; }

    /// <summary>A repeal prayer is a need when the petitioner broke no law in the last day and is unhappier than this.</summary>
    public required double RepealNeedMaxHappiness { get; init; }

    /// <summary>Happiness the household gains from a granted prayer.</summary>
    public required double GrantedHappiness { get; init; }

    public required double GrantedFaith { get; init; }

    public required double LapsedNeedHappinessLoss { get; init; }

    public required double LapsedNeedFaithLoss { get; init; }

    public required double LapsedWhimHappinessLoss { get; init; }

    public required double LapsedWhimFaithLoss { get; init; }

    /// <summary>Label of the card's one button. Letting the countdown run out is the refusal, so it has no button.</summary>
    public required string GrantLabel { get; init; }

    /// <summary>Feed line when the god smites someone whose prayer was open – that prayer counts as refused.</summary>
    public required string SmittenText { get; init; }

    /// <summary>
    /// Feed line for a prayer of real need that was still open when the god could no longer answer it (THE RESET, or
    /// the town was lost) – that prayer counts as refused.
    /// </summary>
    public required string UnansweredText { get; init; }

    /// <summary>A house prayer is a need when more people live in the petitioner's house than it holds.</summary>
    public required PetitionKindConfig House { get; init; }

    public required PetitionKindConfig Food { get; init; }

    public required PetitionKindConfig Repeal { get; init; }

    /// <summary>The settings of one kind.</summary>
    public PetitionKindConfig Kind(PetitionKind kind) => kind switch
    {
        PetitionKind.House => House,
        PetitionKind.Food => Food,
        _ => Repeal,
    };
}
