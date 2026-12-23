namespace Spg.Core.Config;

/// <summary>
/// Friendships, chatter, mourning, gossip and grudges (docs/design-v0.3.md §B4, §B5). Durations are in game years – a year is only a few
/// days long – and the systems convert them.
/// </summary>
public sealed record TiesConfig
{
    /// <summary>Hours of the day at which the town looks who is together with whom.</summary>
    public required IReadOnlyList<int> SampleHours { get; init; }

    /// <summary>How many people around them a villager spends each of those hours with (others may pick them too).</summary>
    public required int CompanionsPerSample { get; init; }

    /// <summary>How many not-yet-friends a villager keeps track of.</summary>
    public required int MaxAcquaintances { get; init; }

    public required int AdultMaxFriends { get; init; }

    public required int AdultMaxGrudges { get; init; }

    public required int ChildMaxFriends { get; init; }

    public required int ChildMaxGrudges { get; init; }

    /// <summary>Years until two people who are together at every sampled hour become friends.</summary>
    public required double FriendYears { get; init; }

    /// <summary>The same for two people whose traits are alike.</summary>
    public required double AlikeFriendYears { get; init; }

    /// <summary>Alike = obedience, faith and greed differ by at most this much on average.</summary>
    public required double AlikeMaxDifference { get; init; }

    /// <summary>Years without contact after which a full-strength friendship is gone.</summary>
    public required double FadeYears { get; init; }

    /// <summary>Years after which a grudge is gone if the other gives no new offence.</summary>
    public required double GrudgeFadeYears { get; init; }

    /// <summary>Tiles within which people see a theft, a violent death or a ruling, and within which a grudge meets its target.</summary>
    public required int WitnessRange { get; init; }

    /// <summary>What a tale does to a friend who hears it, as a share of what it did to who saw it.</summary>
    public required double HearsayShare { get; init; }

    /// <summary>Crossed grudges between two families that make a feud.</summary>
    public required int FeudMinGrudges { get; init; }

    public required TheftGrudgeConfig Theft { get; init; }

    public required ResentmentConfig Resentment { get; init; }

    public required FearConfig Fear { get; init; }

    public required QuarrelConfig Quarrel { get; init; }

    /// <summary>Happiness both friends gain when they meet at the plaza, the fields or the temple.</summary>
    public required double ChatterHappiness { get; init; }

    public required MourningConfig Mourning { get; init; }

    public required InfluenceConfig Influence { get; init; }

    public required CharityConfig Charity { get; init; }

    public required RingleaderConfig Ringleader { get; init; }

    public required ProphetRoleConfig Prophet { get; init; }
}
