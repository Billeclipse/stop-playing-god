using Spg.Core.Judgment;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Judgment;

/// <summary>Builds synthetic runs for judgment tests – no town involved, proving the module is generic.</summary>
public sealed class JudgmentFixture
{
    public ActionLog Log { get; } = new();

    public Dictionary<string, double> Metrics { get; } = new();

    public double Years { get; set; } = 20;

    public double TicksPerDay { get; set; } = 24;

    public static VerdictConfig Config => TestConfig.Default.Verdict!;

    public JudgmentFixture Player(string kind, long tick = 0, string? subject = null, params string[] tags)
    {
        Log.Record(new ActionRecord(tick, ActionSource.Player, kind, subject, tags));
        return this;
    }

    /// <summary>Punishes <paramref name="times"/> people who had done something before, but nothing that counts now.</summary>
    public JudgmentFixture Lapsed(int times)
    {
        for (var i = 0; i < times; i++)
        {
            Log.Record(new ActionRecord(i * 1000, ActionSource.Player, "Smite", "No Stealing", ["only"], Value: 2));
        }

        return this;
    }

    public JudgmentFixture Repeat(int times, string kind, string? subject = null, params string[] tags)
    {
        for (var i = 0; i < times; i++)
        {
            Player(kind, i * 1000, subject, tags);
        }

        return this;
    }

    public RunRecord Build() => new(Log, Years, TicksPerDay, TicksPerDay * 3, Metrics);
}
