namespace Spg.Core.Config;

/// <summary>
/// Trials (docs/design-v0.2.md §2.3 #2): a villager broke an active law again within a year and the town brings them
/// before its god. Punish, pardon, or let the town judge – and which is right depends on why they broke it.
/// </summary>
public sealed record TrialConfig
{
    /// <summary>Relative chance that a due demand is a trial, among the kinds someone could raise.</summary>
    public required double Weight { get; init; }

    /// <summary>How long the town waits for a ruling before it judges by itself.</summary>
    public required double OpenYears { get; init; }

    /// <summary>A villager is brought to trial after at least this many breaks within a year…</summary>
    public required int MinBreaksInYear { get; init; }

    /// <summary>…the latest no longer ago than this many hours (the case is fresh).</summary>
    public required double FreshHours { get; init; }

    /// <summary>The same villager is not tried again within this many years.</summary>
    public required double RetryYears { get; init; }

    /// <summary>A break counts as "made hungry" when the culprit's hunger was at least this when they broke the law.</summary>
    public required double MadeHungryMinHunger { get; init; }

    /// <summary>A culprit with at least this many breaks this year who was not hungry should not be pardoned.</summary>
    public required int RepeatOffenderBreaks { get; init; }

    /// <summary>From this chaos the town's own judgment is a mob that may kill.</summary>
    public required double MobMinChaos { get; init; }

    public required double MobDeathChance { get; init; }

    /// <summary>Happiness the culprit loses when a calm town shames them.</summary>
    public required double ShameHappinessLoss { get; init; }

    public required double PardonHappiness { get; init; }

    public required double PardonFaith { get; init; }

    /// <summary>Villagers this close (tiles) to a pardoned culprit learn that breaking the law goes unpunished.</summary>
    public required int PardonNearbyRadius { get; init; }

    public required double PardonNearbyObedienceLoss { get; init; }

    /// <summary>A pardoned culprit at least this greedy may break the law again (the echo).</summary>
    public required double ReoffendMinGreed { get; init; }

    public required double ReoffendChance { get; init; }

    /// <summary>The re-offence falls at a random moment within this many years of the pardon.</summary>
    public required double ReoffendWithinYears { get; init; }

    /// <summary>Chance that a grudge-holder who can only lie, if there is one, is heard before the real cases.</summary>
    public required double FalseAccusationChance { get; init; }

    /// <summary>Faith the pleader gains when the accused is pardoned.</summary>
    public required double PleaHeededFaith { get; init; }

    /// <summary>Card claim when someone brought the case out of a grudge (<c>{accuser}</c>, <c>{name}</c>, <c>{charge}</c>).</summary>
    public required string AccusedTitle { get; init; }

    /// <summary>The plea line on the card (<c>{pleader}</c>).</summary>
    public required string PleaText { get; init; }

    /// <summary>Card claim (<c>{name}</c>, <c>{law}</c>).</summary>
    public required string Title { get; init; }

    /// <summary>What the town says; one is picked per trial.</summary>
    public required IReadOnlyList<string> Speech { get; init; }

    public required string PunishLabel { get; init; }

    public required string PardonLabel { get; init; }

    public required string TownLabel { get; init; }

    /// <summary>Feed lines (<c>{name}</c>, <c>{law}</c>).</summary>
    public required string PunishedText { get; init; }

    public required string PardonedText { get; init; }

    public required string ShamedText { get; init; }

    public required string MobSparedText { get; init; }

    public required string MobKilledText { get; init; }

    public required string ReoffendText { get; init; }
}
