namespace Spg.Core.Config;

/// <summary>Numbers behind the laws and the behaviours they regulate (stealing, worship, rest…).</summary>
public sealed record LawsConfig
{
    public required LawRuleConfig LimitOfChildren { get; init; }

    public required LawRuleConfig NoStealing { get; init; }

    public required LawRuleConfig RestDay { get; init; }

    public required LawRuleConfig Worship { get; init; }

    /// <summary>Added to every break chance for each active law beyond the first: more laws, more breaking.</summary>
    public required double ExtraChancePerActiveLaw { get; init; }

    public required double MaxBreakChance { get; init; }

    /// <summary>Max children per couple under <c>LimitOfChildren</c>.</summary>
    public required int ChildLimit { get; init; }

    /// <summary>Day of week (0-based) that is the rest day.</summary>
    public required int RestDayOfWeek { get; init; }

    public required double RestDayHappinessPerHour { get; init; }

    public required int WorshipHour { get; init; }

    /// <summary>A thief eats this many meals' worth of food at once.</summary>
    public required double StealMealMultiplier { get; init; }

    /// <summary>Villagers greedier than this sometimes want more than their share.</summary>
    public required double GreedStealThreshold { get; init; }

    /// <summary>Chance (× greed) that a greedy villager tries to take extra at a meal.</summary>
    public required double StealDesire { get; init; }

    public required double WorshipFaithGain { get; init; }

    public required double WorshipHappiness { get; init; }

    /// <summary>Faith lost by everyone per recent law change (the first change in a while is free).</summary>
    public required double FaithLossPerRecentChange { get; init; }

    public required double ChangePressureDecayPerDay { get; init; }
}
