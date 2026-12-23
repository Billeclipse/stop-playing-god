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

    /// <summary>Lasting scars of riots, fires and defiance (slow decay; feeds chaos).</summary>
    public double Unrest { get; set; }

    /// <summary>
    /// Residents the morning rehousing could not fit into any house with room (still above capacity) and whom a new
    /// house would take – not children who may not live alone. Builders work while this is above zero, so a baby born
    /// into a full house doesn't call them out when there is room next door.
    /// </summary>
    public int HousingShortage { get; set; }

    /// <summary>Decaying count of recent law breaks (feeds chaos).</summary>
    public double LawBreakPressure { get; set; }

    /// <summary>Decaying count of recent law changes (erratic decrees cost faith).</summary>
    public double LawChangePressure { get; set; }

    /// <summary>
    /// Identifies one batch of player commands: every tick that applies commands opens a new batch, and all
    /// commands applied while paused (until time moves again) share one. A *decision* (e.g. one decree that changes
    /// several laws) is "everything in one batch" – never "everything in one tick", which paused input would merge.
    /// </summary>
    public long CommandBatch { get; set; }

    /// <summary>True while commands applied during a pause keep joining the current batch.</summary>
    public bool PausedBatchOpen { get; set; }

    /// <summary>Batch of the most recent law change (several changes in one batch count as one decree).</summary>
    public long? LastLawChangeBatch { get; set; }

    /// <summary>Absolute hour until which mass defiance multiplies break chances.</summary>
    public long DefiantUntilHour { get; set; }

    /// <summary>Index of the highest chaos threshold currently reached (-1 = none).</summary>
    public int ChaosBand { get; set; } = -1;

    /// <summary>Tick at which chaos first hit the "lost" level, if ever.</summary>
    public long? FirstLostTick { get; set; }

    /// <summary>
    /// True once chaos has reached the lost level – for good. A lost town hears only THE RESET, has no more births or
    /// newcomers, and tears itself apart (see <see cref="Spg.Core.Config.CollapseConfig"/>).
    /// </summary>
    public bool IsLost { get; set; }

    /// <summary>Ticks spent lost so far – the "suffering" the Verdict counts, and the clock of the collapse.</summary>
    public long LostTicks { get; set; }

    /// <summary>Everything the town waits on its god for – prayers and, later, other kinds of demand – oldest first.</summary>
    public DemandQueue Demands { get; set; } = new();

    /// <summary>Tick at which the next demand is due (null until the first tick schedules it).</summary>
    public long? NextDemandTick { get; set; }

    /// <summary>When strangers last came to the gate.</summary>
    public long? LastStrangersTick { get; set; }

    /// <summary>When two families last brought a feud before the god.</summary>
    public long? LastFeudTick { get; set; }

    /// <summary>When a ringleader was last brought before the god.</summary>
    public long? LastRingleaderTick { get; set; }

    /// <summary>The town's one prophet, if it has one.</summary>
    public int? ProphetId { get; set; }

    /// <summary>When a prophet last made a claim.</summary>
    public long? LastProphecyTick { get; set; }

    /// <summary>What people saw since the last telling; told to their friends the next morning.</summary>
    public List<Tale> Tales { get; set; } = new();

    /// <summary>Consequences waiting to come back (a pardoned thief, raiders), in the order they were scheduled.</summary>
    public List<ScheduledEcho> Echoes { get; set; } = new();

    /// <summary>Full state of the run's random generator after the last tick (see <see cref="Randomness.IStatefulRandom"/>).</summary>
    public ulong RngState { get; set; }

    /// <summary>False if the run used a generator whose state can't be saved – such a state cannot be resumed.</summary>
    public bool RngStateValid { get; set; }

    /// <summary>Player commands queued for the next tick. Part of the state so a save taken mid-input resumes exactly.</summary>
    public List<ICommand> PendingCommands { get; set; } = new();

    /// <summary>What THE RESET saw, once it happened.</summary>
    public ResetRecord? Reset { get; set; }

    /// <summary>Why the run ended, once it has.</summary>
    public RunEndReason? EndReason { get; set; }

    /// <summary>What the god did and how the world reacted – the evidence for the Verdict.</summary>
    public Judgment.ActionLog Log { get; set; } = new();

    /// <summary>True once the run has ended (Reset or extinction). A finished run ignores further ticks.</summary>
    public bool RunEnded { get; set; }

    [JsonIgnore]
    public bool TownLost => IsLost;

    public bool IsLawActive(LawId law) => ActiveLaws.Contains(law);

    /// <summary>Population count (alive villagers).</summary>
    [JsonIgnore]
    public int Population => Villagers.Count;
}
