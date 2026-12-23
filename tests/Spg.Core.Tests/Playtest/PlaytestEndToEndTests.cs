using Spg.Core.Tests.Support;
using Spg.Playtest;
using Spg.Playtest.Records;
using Spg.SimRunner;

namespace Spg.Core.Tests.Playtest;

/// <summary>
/// End to end: the pressure report's latency player writes a playtest log (<c>--playtest-log</c>), and the analyzer
/// reads back what the model says – 5.0 s a card and the same missed share – while the model's run is unchanged.
/// </summary>
public sealed class PlaytestEndToEndTests
{
    private static (PressureReport.Run Run, PlaytestLog Log) Model(long seed, double latency, double speed)
    {
        var config = TestConfig.Default;
        var logs = new SyntheticLogs(config, Path.GetTempPath()); // only used for its recorder; nothing is written
        var recorder = logs.Recorder(seed, speed)!;
        return (PressureReport.Play(config, seed, latency, speed, recorder), recorder.Log);
    }

    [Fact]
    public void TheLatencyPlayer_At5sNormalSeed1_ReadsBackAs5sAndTheSameMisses()
    {
        var (run, log) = Model(1, 5, 1);
        var summary = PlaytestAnalyzer.AnalyzeRun(PlaytestLog.FromJson(log.ToJson()), "synthetic");

        var raised = run.Raised.Values.Sum();
        Assert.Equal(raised, summary.Shown.Sum(kv => kv.Value));
        // The model waits whole ticks: 5 s are 22.75 ticks at 4.55 a second, so it answers after 23 (5.05 s); the log keeps hundredths.
        var ticksPerSecond = TestConfig.Default.Targets.TicksPerSecondAt1x;
        var waited = Math.Round(5 * ticksPerSecond) / ticksPerSecond;
        Assert.Equal(waited, summary.Timing.Unpaused!.Median, tolerance: 0.01);
        Assert.Equal(waited, summary.Timing.Wall!.Median, tolerance: 0.01);
        Assert.Equal(run.Missed.Values.Sum() / (double)raised, summary.Prediction!.RealMissShare, 9);
        Assert.Equal("Normal", summary.Prediction.SpeedName);
        Assert.NotNull(summary.End);
    }

    /// <summary>
    /// At Fastest the model misses cards – here mostly ones that ran out while it was reading them (in the log: checked,
    /// not answered), as it starts on the next card the moment it is free. So for every kind the model's misses lie between the log's "no look at all" and its
    /// timeouts in all, which is the range the summary reports for a human.
    /// </summary>
    [Fact]
    public void AtFastest_TheModelsMisses_LieBetweenNoLookAndAllTimeouts()
    {
        var (run, log) = Model(1, 5, 4);
        var summary = PlaytestAnalyzer.AnalyzeRun(log, "synthetic");

        Assert.True(run.Missed.Values.Sum() > 0);
        foreach (var kind in summary.Timeouts)
        {
            var missed = run.Missed.GetValueOrDefault(kind.Kind);
            Assert.InRange(missed, kind.NeverHovered, kind.TimedOut);
        }

        var share = run.Missed.Values.Sum() / (double)run.Raised.Values.Sum();
        Assert.InRange(share, summary.Prediction!.RealMissShare, summary.Prediction.RealTimeoutShare);
    }

    [Fact]
    public void Recording_DoesNotChangeTheModelsRun()
    {
        var plain = PressureReport.Play(TestConfig.Default, 3, 5, 1);
        var (recorded, _) = Model(3, 5, 1);

        Assert.Equal(plain.Raised.OrderBy(kv => kv.Key), recorded.Raised.OrderBy(kv => kv.Key));
        Assert.Equal(plain.Missed.OrderBy(kv => kv.Key), recorded.Missed.OrderBy(kv => kv.Key));
        Assert.Equal(plain.OpenTime, recorded.OpenTime);
        Assert.Equal(plain.Minutes, recorded.Minutes);
    }

    [Fact]
    public void ThePlaytestReport_FillsInTheModelsPrediction()
    {
        var (run, log) = Model(1, 5, 1);
        var summary = PlaytestReport.WithPrediction(TestConfig.Default, PlaytestAnalyzer.AnalyzeRun(log, "synthetic"));

        var raised = run.Raised.Values.Sum();
        Assert.Equal(run.Missed.Values.Sum() / (double)raised, summary.Prediction!.PredictedMissShare!.Value, 9);
        Assert.Contains("predicts **", PlaytestMarkdown.Render(summary), StringComparison.Ordinal);
    }

    [Fact]
    public void ThePlaytestReport_ReadsAFolderOfLogs()
    {
        var dir = Directory.CreateTempSubdirectory("spg-playtest-").FullName;
        try
        {
            File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "playtest-time.json"), Path.Combine(dir, "a.json"));
            File.WriteAllText(Path.Combine(dir, "b.json"), Model(2, 5, 1).Log.ToJson());
            var output = new StringWriter();
            var original = Console.Out;
            Console.SetOut(output);
            int code;
            try
            {
                code = PlaytestReport.Run(TestConfig.Default, new RunnerOptions { Report = "playtest", PlaytestDir = dir });
            }
            finally
            {
                Console.SetOut(original);
            }

            Assert.Equal(0, code);
            var text = output.ToString();
            Assert.Contains("# Across 2 run(s)", text, StringComparison.Ordinal);
            Assert.Contains("a.json was played on different tuning", text, StringComparison.Ordinal); // the fixture's fake hashes
            Assert.DoesNotContain("b.json was played on different tuning", text, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void TheSyntheticLog_HasTheRecordsAHumanLogHas()
    {
        var log = Model(1, 5, 1).Log;
        Assert.NotEmpty(log.Records.OfType<CardShownRecord>());
        Assert.NotEmpty(log.Records.OfType<CardHoveredRecord>());
        Assert.NotEmpty(log.Records.OfType<FindPressedRecord>());
        Assert.NotEmpty(log.Records.OfType<AnsweredRecord>());
        Assert.NotEmpty(log.Records.OfType<TownSampleRecord>());
        Assert.Single(log.Records.OfType<RunEndedRecord>());
    }
}
