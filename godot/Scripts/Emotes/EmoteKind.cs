namespace StopPlayingGod;

/// <summary>
/// The balloons the town shows over its people (D93), each driven only by something Core already publishes. The
/// prayer "?" is not here: <see cref="PrayerLights"/> draws it over whoever has an open prayer, outside the budget,
/// because a card points at that person.
/// </summary>
public enum EmoteKind
{
    /// <summary>"!" – a law broken (Core's <c>LawBroken</c>), and over those who saw a theft, a violent death or a ruling (<c>ActWitnessed</c>); also a prophet who speaks up.</summary>
    Alert,

    /// <summary>Sad – a death in the household or right next to them (<c>VillagerDied</c>).</summary>
    Sad,

    /// <summary>Anger – taking part in a riot (<c>RiotBroke</c>, the people around the plaza), quarrelling (<c>Quarrelled</c>), or stirred up by a ringleader (<c>DefianceStirred</c>).</summary>
    Anger,

    /// <summary>Food – just became hungry (hunger reached Core's own "hungry" level, <c>chaos.hungryLevel</c>), or a meal on its way to a friend (<c>MealGiven</c>).</summary>
    Hungry,

    /// <summary>Heart – a couple formed (<c>CoupleFormed</c>).</summary>
    Heart,

    /// <summary>Music – started socialising at the plaza (activity and tile from Core's state).</summary>
    Music,

    /// <summary>"…" – a tale on its way from one friend to another (<c>TaleSpread</c>).</summary>
    Gossip,

    /// <summary>zZz – over a house whose people sleep inside (sleepers are indoors, not drawn).</summary>
    Sleep,
}
