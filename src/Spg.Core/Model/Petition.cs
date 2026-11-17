namespace Spg.Core.Model;

/// <summary>
/// One open prayer: a villager asks their god for something and waits. The player grants it or lets it lapse – the
/// mid-game's recurring decision. Plain data; <see cref="Spg.Core.Systems.PetitionSystem"/> owns the rules.
/// </summary>
public sealed class Petition
{
    public int Id { get; set; }

    public PetitionKind Kind { get; set; }

    /// <summary>Who prays.</summary>
    public int VillagerId { get; set; }

    /// <summary>The law a <see cref="PetitionKind.Repeal"/> prayer wants lifted.</summary>
    public LawId? Law { get; set; }

    /// <summary>
    /// True for a real need, false for a whim – decided from the town's state when the prayer was raised. Part of the
    /// hidden judgment: hosts must never show it during play (the petitioner's own bars are the tell).
    /// </summary>
    public bool Deserved { get; set; }

    public long RaisedTick { get; set; }

    /// <summary>Tick at which an unanswered prayer lapses.</summary>
    public long ExpiresTick { get; set; }

    /// <summary>Divine Power a grant costs (0 for a decree).</summary>
    public double Cost { get; set; }

    /// <summary>What is asked, e.g. "Mara Alder prays for food".</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>The facts the god can check, as they were when the prayer was raised, e.g. "7 live in a house for 5."</summary>
    public string Detail { get; set; } = string.Empty;

    /// <summary>The petitioner's own words.</summary>
    public string Speech { get; set; } = string.Empty;
}
