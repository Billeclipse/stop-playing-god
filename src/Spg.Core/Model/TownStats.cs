namespace Spg.Core.Model;

/// <summary>
/// Cumulative counters for the whole run. Cheap to keep, and both SimRunner and the end-of-run summary need them.
/// </summary>
public sealed class TownStats
{
    public int Births { get; set; }

    public int Deaths { get; set; }

    public Dictionary<DeathCause, int> DeathsByCause { get; set; } = new();

    public int PeakPopulation { get; set; }

    public int HousesBuilt { get; set; }

    public int CouplesFormed { get; set; }

    public int LawsBroken { get; set; }

    public double PeakChaos { get; set; }

    /// <summary>Sum of average happiness sampled once per in-game day, used for run-wide averages.</summary>
    public double HappinessDailySum { get; set; }

    /// <summary>Number of daily samples in <see cref="HappinessDailySum"/>.</summary>
    public int HappinessSamples { get; set; }
}
