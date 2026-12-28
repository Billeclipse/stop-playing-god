namespace Spg.Core.Model;

/// <summary>
/// One open prayer: a villager asks their god for something and waits. The player grants it or lets it lapse – the
/// mid-game's recurring decision, and the first kind of <see cref="Demand"/>. Plain data;
/// <see cref="Spg.Core.Demands.PrayerKind"/> owns the rules.
/// </summary>
public sealed class Petition : Demand
{
    /// <summary>Id of the prayer kind among demands.</summary>
    public const string KindName = "prayer";

    /// <summary>The one button a prayer card has.</summary>
    public const string GrantOption = "grant";

    /// <summary>The default: nobody answered.</summary>
    public const string UnansweredOption = "unanswered";

    public PetitionKind Kind { get; set; }

    /// <summary>Who prays.</summary>
    public int VillagerId { get; set; }

    /// <summary>The law a <see cref="PetitionKind.Repeal"/> prayer wants lifted.</summary>
    public LawId? Law { get; set; }

    /// <summary>
    /// True for a real need, false for a whim – decided from the town's state when the prayer was raised. Part of the
    /// hidden judgment: hosts must never show it during play (<see cref="Detail"/> is the tell).
    /// </summary>
    public bool Deserved { get; set; }

    /// <summary>The petitioner's hunger when they prayed.</summary>
    public double Hunger { get; set; }

    /// <summary>How many lived in the petitioner's house when they prayed (0 if homeless).</summary>
    public int HomeResidents { get; set; }

    /// <summary>How many that house was for (0 if homeless).</summary>
    public int HomeCapacity { get; set; }

    /// <summary>Whether they had broken any law within <c>divinePower.recentBreakWindowHours</c> when they prayed.</summary>
    public bool BrokeLawLately { get; set; }

    /// <summary>Divine Power a grant costs (0 for a decree).</summary>
    public double Cost { get; set; }

    /// <inheritdoc />
    public override string KindId => KindName;

    /// <inheritdoc />
    public override int? SubjectId => VillagerId;

    /// <summary>The facts the god can check in the inspector, as they were when the prayer was raised, e.g. "7 live in their house for 5."</summary>
    public string Detail { get; set; } = string.Empty;
}
