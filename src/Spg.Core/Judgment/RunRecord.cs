namespace Spg.Core.Judgment;

/// <summary>Plain <see cref="IRunRecord"/> implementation the host fills in at the end of a run.</summary>
public sealed class RunRecord(ActionLog log, double durationYears, double ticksPerDay, double ticksPerYear, IReadOnlyDictionary<string, double> metrics) : IRunRecord
{
    public ActionLog Log { get; } = log;

    public double DurationYears { get; } = durationYears;

    public double TicksPerDay { get; } = ticksPerDay;

    public double TicksPerYear { get; } = ticksPerYear;

    public IReadOnlyDictionary<string, double> Metrics { get; } = metrics;

    public double Metric(string name, double fallback = 0) => Metrics.TryGetValue(name, out var v) ? v : fallback;
}
