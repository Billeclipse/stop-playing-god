namespace Spg.Core.Config;

/// <summary>The god's economy: power regenerates from faith, powers cost it.</summary>
public sealed record DivinePowerConfig
{
    public required double Start { get; init; }

    public required double Max { get; init; }

    public required double BaseRegenPerHour { get; init; }

    public required double RegenPerFaithPerHour { get; init; }

    public required double BlessCost { get; init; }

    public required double BlessFood { get; init; }

    /// <summary>Extra food per villager, so a blessing still matters in a big, hungry town.</summary>
    public required double BlessFoodPerVillager { get; init; }

    public required double BlessHappiness { get; init; }

    public required int BlessRadius { get; init; }

    public required double SmiteCost { get; init; }

    /// <summary>Witnesses' obedience rises (fear) when someone is smitten…</summary>
    public required double SmiteObedienceGain { get; init; }

    /// <summary>…and everyone's happiness drops.</summary>
    public required double SmiteHappinessLoss { get; init; }

    /// <summary>
    /// A smitten villager who broke a law within this many years counts as a punished rule-breaker. Everything on screen says
    /// "this year" and the Verdict "in over a year": change those texts with it.
    /// </summary>
    public required double SmiteGuiltYears { get; init; }

    /// <summary>Who prays to lift a law and broke one within this many in-game hours only has a wish, not a need.</summary>
    public required double RecentBreakWindowHours { get; init; }

    public required double InspireCost { get; init; }

    public required int InspireRadius { get; init; }

    public required double InspireDurationHours { get; init; }

    /// <summary>Unrest a blessing soothes (lasting scars of riots and fires fade with care).</summary>
    public required double BlessUnrestRelief { get; init; }

    /// <summary>Unrest an inspiration soothes.</summary>
    public required double InspireUnrestRelief { get; init; }

    public required double InspireObedienceBonus { get; init; }

    /// <summary>Blessing one villager: cheaper than an area, their whole house rejoices, no bread.</summary>
    public required double BlessOneCost { get; init; }

    public required double BlessOneHappiness { get; init; }

    /// <summary>Inspiring one villager: cheaper than an area…</summary>
    public required double InspireOneCost { get; init; }

    /// <summary>…and part of it stays, so their friends follow in time.</summary>
    public required double InspireOneObedience { get; init; }
}
