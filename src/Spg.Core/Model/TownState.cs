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

    /// <summary>True once the run has ended (Reset or extinction). A finished run ignores further ticks.</summary>
    public bool RunEnded { get; set; }

    /// <summary>Population count (alive villagers).</summary>
    [JsonIgnore]
    public int Population => Villagers.Count;
}
