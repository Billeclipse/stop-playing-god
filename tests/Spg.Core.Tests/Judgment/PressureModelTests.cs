using Spg.SimRunner;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Judgment;

/// <summary>
/// The pressure report's latency player (design-v0.2 §7): a card is missed only when its countdown runs out before
/// the player reaches it. The report's numbers are a model; these tests pin down that the model counts what it says.
/// </summary>
public sealed class PressureModelTests
{
    [Fact]
    public void AnInstantReader_MissesNothing()
    {
        var run = PressureReport.Play(TestConfig.Default, 2, latencySeconds: 0.1, speed: 1);
        Assert.True(run.Raised.Values.Sum() > 10);
        Assert.Equal(0, run.Missed.Values.Sum());
    }

    [Fact]
    public void AReaderSlowerThanEveryCountdown_MissesNearlyEverything()
    {
        var run = PressureReport.Play(TestConfig.Default, 2, latencySeconds: 1000, speed: 1);
        var raised = run.Raised.Values.Sum();
        Assert.True(run.Missed.Values.Sum() >= raised - run.Dropped - TestConfig.Default.Demands.MaxOpen, $"{run.Missed.Values.Sum()} of {raised} missed, {run.Dropped} dropped");
    }

    [Fact]
    public void SpeedIsRisk_AndTheModelIsDeterministic()
    {
        var normal = PressureReport.Play(TestConfig.Default, 4, latencySeconds: 5, speed: 1);
        var fastest = PressureReport.Play(TestConfig.Default, 4, latencySeconds: 5, speed: 4);
        Assert.True(fastest.Missed.Values.Sum() > normal.Missed.Values.Sum());
        Assert.Equal(normal, PressureReport.Play(TestConfig.Default, 4, latencySeconds: 5, speed: 1), RunComparer.Instance);
    }

    /// <summary>Compares the counts of two runs (records with dictionaries and arrays compare by reference).</summary>
    private sealed class RunComparer : IEqualityComparer<PressureReport.Run>
    {
        public static readonly RunComparer Instance = new();

        public bool Equals(PressureReport.Run? a, PressureReport.Run? b) =>
            a is not null && b is not null && a.Raised.OrderBy(kv => kv.Key).SequenceEqual(b.Raised.OrderBy(kv => kv.Key))
            && a.Missed.OrderBy(kv => kv.Key).SequenceEqual(b.Missed.OrderBy(kv => kv.Key)) && a.OpenTime.SequenceEqual(b.OpenTime);

        public int GetHashCode(PressureReport.Run run) => run.Raised.Values.Sum();
    }
}
