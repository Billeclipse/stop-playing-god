namespace Spg.Core.Judgment;

/// <summary>
/// Everything a verdict criterion may look at: the log, the run length, and named metrics supplied by the host
/// game (e.g. "averageHappiness"). Criteria depend on this interface only – never on town types.
/// </summary>
public interface IRunRecord
{
    ActionLog Log { get; }

    double DurationYears { get; }

    double TicksPerDay { get; }

    double TicksPerYear { get; }

    /// <summary>A named metric, or <paramref name="fallback"/> if the host did not provide it.</summary>
    double Metric(string name, double fallback = 0);
}
