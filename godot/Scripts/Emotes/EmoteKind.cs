namespace StopPlayingGod;

/// <summary>
/// The balloons the town shows over its people (D93), each driven only by something Core already publishes. The
/// prayer "?" is not here: <see cref="PrayerLights"/> draws it over whoever has an open prayer, outside the budget,
/// because a card points at that person.
/// </summary>
public enum EmoteKind
{
    /// <summary>"!" – a law broken (Core's <c>LawBroken</c>).</summary>
    Alert,

    /// <summary>Sad – a death in the household or right next to them (<c>VillagerDied</c>).</summary>
    Sad,

    /// <summary>Anger – taking part in a riot (<c>RiotBroke</c>, the people around the plaza).</summary>
    Anger,

    /// <summary>Food – just became hungry (hunger reached Core's own "hungry" level, <c>chaos.hungryLevel</c>).</summary>
    Hungry,

    /// <summary>Heart – a couple formed (<c>CoupleFormed</c>).</summary>
    Heart,

    /// <summary>Music – started socialising at the plaza (activity and tile from Core's state).</summary>
    Music,

    /// <summary>zZz – over a house whose people sleep inside (sleepers are indoors, not drawn).</summary>
    Sleep,
}
