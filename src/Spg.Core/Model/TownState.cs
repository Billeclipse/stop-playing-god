using System.Text.Json.Serialization;

namespace Spg.Core.Model;

/// <summary>
/// The complete, serializable state of one run. Everything needed to continue a run lives here (plus the RNG
/// state, which <see cref="Spg.Core.Randomness.SeededRandom"/> exposes), so save/load later is just JSON.
/// </summary>
public sealed class TownState
{
    public long Seed { get; set; }

    /// <summary>Number of ticks already simulated. The next call to Tick processes this tick number.</summary>
    public long Tick { get; set; }

    public int NextVillagerId { get; set; } = 1;

    public int NextHouseId { get; set; } = 1;

    public double Food { get; set; }

    public List<Villager> Villagers { get; set; } = new();

    public List<House> Houses { get; set; } = new();

    public ConstructionSite? Construction { get; set; }

    public TownStats Stats { get; set; } = new();

    /// <summary>Laws currently in force, kept sorted so serialization is stable.</summary>
    public List<LawId> ActiveLaws { get; set; } = new();

    /// <summary>Town-level disorder 0–100. Never shown as a score; it is the visible symptom of the spiral.</summary>
    public double Chaos { get; set; }

    /// <summary>Divine Power available for blessings, smiting and inspiration.</summary>
    public double DivinePower { get; set; }

    /// <summary>Decaying count of recent law breaks (feeds chaos).</summary>
    public double LawBreakPressure { get; set; }

    /// <summary>Decaying count of recent law changes (erratic decrees cost faith).</summary>
    public double LawChangePressure { get; set; }

    /// <summary>Tick of the most recent law change (several changes in one tick count as one decree).</summary>
    public long? LastLawChangeTick { get; set; }

    /// <summary>Absolute hour until which mass defiance multiplies break chances.</summary>
    public long DefiantUntilHour { get; set; }

    /// <summary>Index of the highest chaos threshold currently reached (-1 = none).</summary>
    public int ChaosBand { get; set; } = -1;

    /// <summary>Tick at which chaos first hit the "lost" level, if ever.</summary>
    public long? TownLostAtTick { get; set; }

    /// <summary>What the god did and how the world reacted – the evidence for the Verdict.</summary>
    public Judgment.ActionLog Log { get; set; } = new();

    /// <summary>True once the run has ended (Reset or extinction). A finished run ignores further ticks.</summary>
    public bool RunEnded { get; set; }

    [JsonIgnore]
    public bool TownLost => TownLostAtTick is not null;

    public bool IsLawActive(LawId law) => ActiveLaws.Contains(law);

    /// <summary>Population count (alive villagers).</summary>
    [JsonIgnore]
    public int Population => Villagers.Count;
}
