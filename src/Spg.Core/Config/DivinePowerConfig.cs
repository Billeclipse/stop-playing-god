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

    /// <summary>A smitten villager who broke a law within this many days counts as a punished rule-breaker.</summary>
    public required double RecentBreakWindowDays { get; init; }

    public required double InspireCost { get; init; }

    public required int InspireRadius { get; init; }

    public required double InspireDurationHours { get; init; }

    public required double InspireObedienceBonus { get; init; }
}
