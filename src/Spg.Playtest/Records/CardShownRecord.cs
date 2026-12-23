namespace Spg.Playtest.Records;

/// <summary>A demand card appeared on the rail. Everything after it about this card is measured from here.</summary>
public sealed record CardShownRecord : PlaytestRecord
{
    public required int DemandId { get; init; }

    /// <summary>The card's kind, e.g. "prayer" or "trial" (<see cref="PlaytestNames"/>).</summary>
    public required string Kind { get; init; }

    /// <summary>A prayer's sub-kind ("House", "Food", "Repeal"); null for other kinds.</summary>
    public string? PrayerKind { get; init; }

    /// <summary>The villager the card is about, if any (strangers concern the whole town).</summary>
    public int? SubjectId { get; init; }

    /// <summary>The subject's house when the card appeared, if they have one – hovering it is a check.</summary>
    public int? SubjectHouseId { get; init; }

    /// <summary>Rail slot, 0 = leftmost.</summary>
    public required int Slot { get; init; }

    /// <summary>Cards open including this one.</summary>
    public required int CardsOpen { get; init; }

    /// <summary>The chosen speed multiplier when it appeared.</summary>
    public required double Speed { get; init; }
}
