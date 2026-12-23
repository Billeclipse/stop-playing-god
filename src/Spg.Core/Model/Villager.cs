using System.Text.Json.Serialization;

namespace Spg.Core.Model;

/// <summary>
/// One person in the town. Plain data only (ECS-lite): every rule that changes a villager lives in a system.
/// Ages are stored in in-game hours so the time scale stays configurable.
/// </summary>
public sealed class Villager
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string FamilyName { get; set; } = string.Empty;

    public Sex Sex { get; set; }

    public long AgeHours { get; set; }

    public LifeStage Stage { get; set; }

    public Needs Needs { get; set; } = new();

    public Traits Traits { get; set; } = new();

    public Activity Activity { get; set; }

    /// <summary>Activity of the previous tick; lets the activity system move villagers only when they switch tasks.</summary>
    public Activity PreviousActivity { get; set; }

    public TilePos Tile { get; set; }

    public int? HomeId { get; set; }

    public int? PartnerId { get; set; }

    public int? MotherId { get; set; }

    public int? FatherId { get; set; }

    public int ChildrenCount { get; set; }

    /// <summary>Children with the current partner (reset when a new couple forms) – what Limit of Children counts.</summary>
    public int ChildrenWithPartner { get; set; }

    /// <summary>Absolute in-game hour before which this villager cannot conceive again.</summary>
    public long FertileAfterHour { get; set; }

    /// <summary>Consecutive hours spent at maximum hunger; starvation kills when it reaches the configured limit.</summary>
    public double StarvingHours { get; set; }

    /// <summary>Absolute in-game hour until which this villager is inspired (temporary obedience boost).</summary>
    public long InspiredUntilHour { get; set; }

    /// <summary>How many times this villager broke a law.</summary>
    public int LawsBroken { get; set; }

    public LawId? LastLawBroken { get; set; }

    /// <summary>Distinct laws this villager ever broke, sorted (lets the Verdict say "who only broke X").</summary>
    public List<LawId> LawsBrokenKinds { get; set; } = new();

    public long? LastLawBrokenTick { get; set; }

    /// <summary>Ticks of this villager's recent law breaks (the last few years) – "breaks this year" for trials.</summary>
    public List<long> RecentBreakTicks { get; set; } = new();

    /// <summary>Hunger at the moment of the last break – whether it was "made hungry" is a trial's deciding fact.</summary>
    public double? LastBreakHunger { get; set; }

    /// <summary>When this villager was last brought to trial.</summary>
    public long? LastTrialTick { get; set; }

    /// <summary>Day on which this villager last decided whether to obey the Rest Day law.</summary>
    public long? RestDayDecisionDay { get; set; }

    /// <summary>True if that decision was to work anyway.</summary>
    public bool RestDayDefiant { get; set; }

    /// <summary>Friends and grudges, oldest first (capped by age; see <see cref="Spg.Core.Systems.TieSystem"/>).</summary>
    public List<Tie> Ties { get; set; } = new();

    /// <summary>People this villager is getting to know (a short, capped list).</summary>
    public List<Acquaintance> Acquaintances { get; set; } = new();

    /// <summary>The deaths this villager is mourning right now.</summary>
    public List<Grief> Griefs { get; set; } = new();

    /// <summary>Resentment and fear that are still wearing off.</summary>
    public List<Feeling> Feelings { get; set; } = new();

    /// <summary>Their latest theft that a friend saw – what they may confess.</summary>
    public SeenTheft? SeenTheft { get; set; }

    /// <summary>When this villager last confessed.</summary>
    public long? LastConfessionTick { get; set; }

    /// <summary>The living parents who shaped this villager when they grew up.</summary>
    public List<Upbringer> RaisedBy { get; set; } = new();

    /// <summary>Absolute in-game hour until which this villager, stirred by a ringleader, breaks laws far more often.</summary>
    public long DefiantUntilHour { get; set; }

    /// <summary>Day on which this villager last shared a meal.</summary>
    public long? LastMealGivenDay { get; set; }

    /// <summary>A mourner who has not been to the temple yet.</summary>
    public bool TempleVisitDue { get; set; }

    /// <summary>Absolute in-game hour until which this mourner kneels at the temple.</summary>
    public long TempleVisitUntilHour { get; set; }

    /// <summary>Set when something decided this villager dies this tick; the death system resolves it.</summary>
    public DeathCause? PendingDeath { get; set; }

    /// <summary>How many ties of this kind the villager has.</summary>
    public int CountTies(TieKind kind)
    {
        var count = 0;
        foreach (var t in Ties)
        {
            count += t.Kind == kind ? 1 : 0;
        }

        return count;
    }

    /// <summary>Display name, e.g. "Mira Alder".</summary>
    [JsonIgnore]
    public string FullName => $"{Name} {FamilyName}";
}
