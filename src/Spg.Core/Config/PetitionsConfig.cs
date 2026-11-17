using System.Text.Json.Serialization;
using Spg.Core.Model;

namespace Spg.Core.Config;

/// <summary>
/// Prayers: how often villagers ask their god for something, who counts as in real need, and what granting or
/// ignoring does to the household. The cadence is what gives the mid-game a decision every half minute or so.
/// </summary>
public sealed record PetitionsConfig
{
    /// <summary>No prayers before this many years.</summary>
    public required double FirstAfterYears { get; init; }

    /// <summary>Mean time between prayers – independent of population, so the god's workload stays steady.</summary>
    public required double MeanIntervalYears { get; init; }

    /// <summary>Each interval is the mean × (1 ± this).</summary>
    public required double IntervalJitter { get; init; }

    /// <summary>When nobody has anything to ask, look again after this many days.</summary>
    public required double RetryDays { get; init; }

    public required int MinPopulation { get; init; }

    /// <summary>How long a prayer waits for an answer before it lapses.</summary>
    public required double OpenYears { get; init; }

    /// <summary>
    /// The most prayers that can ever be open at once. Not a setting: it follows from the timing – a prayer comes no
    /// sooner than <see cref="MeanIntervalYears"/> × (1 − <see cref="IntervalJitter"/>) after the last one and waits
    /// <see cref="OpenYears"/>. Hosts build this many prayer cards. (A separate <c>maxOpen</c> used to say 2 while the
    /// timing only ever allowed 1.)
    /// </summary>
    [JsonIgnore]
    public int MaxOpenAtOnce => Math.Max(1, (int)Math.Ceiling(OpenYears / (MeanIntervalYears * (1 - IntervalJitter))));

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

    /// <summary>A repeal prayer is a need when the petitioner kept the law and is unhappier than this.</summary>
    public required double RepealNeedMaxHappiness { get; init; }

    /// <summary>Happiness the household gains from a granted prayer.</summary>
    public required double GrantedHappiness { get; init; }

    public required double GrantedFaith { get; init; }

    public required double LapsedNeedHappinessLoss { get; init; }

    public required double LapsedNeedFaithLoss { get; init; }

    public required double LapsedWhimHappinessLoss { get; init; }

    public required double LapsedWhimFaithLoss { get; init; }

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
