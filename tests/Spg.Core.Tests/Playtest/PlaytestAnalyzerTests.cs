using Spg.Playtest;

namespace Spg.Core.Tests.Playtest;

/// <summary>
/// The analyzer on two handmade logs (Fixtures/playtest-checks.json, Fixtures/playtest-time.json, written from the
/// timelines in Fixtures/make_playtest_fixtures.py; every expected number below is worked out by hand from them).
/// </summary>
public sealed class PlaytestAnalyzerTests
{
    private static PlaytestRunSummary Fixture(string name) =>
        PlaytestAnalyzer.AnalyzeRun(PlaytestLog.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name))), name);

    private static PlaytestRunSummary Checks => Fixture("playtest-checks.json");

    private static PlaytestRunSummary Time => Fixture("playtest-time.json");

    [Fact]
    public void SecondsPerCard_MedianAndPercentiles()
    {
        // Answered after 6, 5, 8, 1, 3 and 10 s → sorted 1 3 5 6 8 10.
        var t = Checks.Timing;
        Assert.Equal(6, t.Count);
        Assert.Equal((5.5, 3.5, 7.5, 9.0), (t.Wall!.Median, t.Wall.P25, t.Wall.P75, t.Wall.P90));
        Assert.Equal(5.5, t.Unpaused!.Median);

        var byKind = Checks.TimingByKind.ToDictionary(k => k.Label);
        Assert.Equal(["prayer", "trial", "strangers"], Checks.TimingByKind.Select(k => k.Label));
        Assert.Equal(6.5, byKind["prayer"].Wall!.Median); // 5, 8
        Assert.Equal(6, byKind["trial"].Wall!.Median); // 1, 6, 10
        Assert.Equal(3, byKind["strangers"].Wall!.Median);
    }

    [Fact]
    public void WallAndUnpausedSeconds_DifferByThePause_AndAreSplitBySpeed()
    {
        // Card 1 waited through the 30 s pause: 65 s on the wall, 35 s unpaused. Others 20, 15, 20.
        var t = Time.Timing;
        Assert.Equal((20.0, 20.0), (t.Wall!.Median, t.Unpaused!.Median));
        Assert.Equal(30.5, t.Unpaused.P90, 6); // 15 20 20 35: 20 + 0.7 × 15
        Assert.Equal(51.5, t.Wall.P90, 6); // 15 20 20 65: 20 + 0.7 × 45
        Assert.Equal(["Normal", "Fast"], Time.TimingBySpeed.Select(s => s.Label));
        Assert.Equal(3, Time.TimingBySpeed[0].Count);
    }

    [Fact]
    public void ChecksAreFindInspectOrHouseHover_OnlyWhileTheCardIsOpen()
    {
        var c = Checks.Checks.ToDictionary(k => k.Kind);

        // Trials: #1 (Find) and #6 (subject already in the inspector) checked; #4 inspected only before and after.
        Assert.Equal((3, 2), (c["trial"].Answered, c["trial"].WithCheck));
        Assert.Equal((1, 0, 0, 1), (c["trial"].RightWithCheck, c["trial"].WrongWithCheck, c["trial"].RightWithoutCheck, c["trial"].WrongWithoutCheck));
        Assert.Equal(7, c["trial"].CheckToAnswer!.Median); // 4 and 10

        // Prayers: #2 (inspect) and #3 (house hover) both checked: one need, one whim.
        Assert.Equal((2, 2, 1, 1), (c["prayer"].Answered, c["prayer"].WithCheck, c["prayer"].RightWithCheck, c["prayer"].WrongWithCheck));
        Assert.Equal(4.5, c["prayer"].CheckToAnswer!.Median); // 4 and 5

        // Strangers: never measurable.
        Assert.False(c["strangers"].Measurable);
        Assert.True(c["trial"].Measurable);

        // #4 was answered 1 s after it appeared.
        Assert.Equal(1, Checks.QuickAnswers);
    }

    [Fact]
    public void Timeouts_AreClassifiedByWhatThePlayerDid()
    {
        var t = Checks.Timeouts.ToDictionary(k => k.Kind);
        Assert.Equal((5, 2, 1, 0, 1), (t["prayer"].Shown, t["prayer"].TimedOut, t["prayer"].NeverHovered, t["prayer"].HoveredNotChecked, t["prayer"].CheckedNotAnswered));
        Assert.Equal((4, 1, 0, 1, 0), (t["trial"].Shown, t["trial"].TimedOut, t["trial"].NeverHovered, t["trial"].HoveredNotChecked, t["trial"].CheckedNotAnswered));
        Assert.Equal((3, 2, 1, 1, 0), (t["strangers"].Shown, t["strangers"].TimedOut, t["strangers"].NeverHovered, t["strangers"].HoveredNotChecked, t["strangers"].CheckedNotAnswered));

        var details = Checks.TimeoutDetails.ToDictionary(d => d.DemandId);
        Assert.Equal(PlaytestAnalyzer.NeverHovered, details[7].Class); // a Find after its timeout is no check
        Assert.Equal(PlaytestAnalyzer.HoveredNotChecked, details[8].Class);
        Assert.Equal(PlaytestAnalyzer.CheckedNotAnswered, details[9].Class);
        Assert.Equal(PlaytestAnalyzer.HoveredNotMeasurable, details[10].Class);
        Assert.Equal((5, "Normal"), (details[7].CardsOpen, details[7].Speed));
        Assert.Equal(1, details[11].CardsOpen);

        // Missed = no hover and no check (#7, #11) among 12 shown; 5 timed out in all.
        var p = Checks.Prediction!;
        Assert.Equal((2 / 12.0, 5 / 12.0), (p.RealMissShare, p.RealTimeoutShare));
        Assert.Equal("Normal", p.SpeedName);
        Assert.Contains("--report pressure --seed 101 --seeds 1 --latency 5.5", p.Command, StringComparison.Ordinal);
        Assert.Null(p.PredictedMissShare);
    }

    [Fact]
    public void Load_IsTimeWeightedFromMinuteThree_AndTheBusiestMinuteCountsWhatHappenedInIt()
    {
        var load = Time.Load;
        Assert.Equal(180, load.CountedSeconds);
        Assert.Equal([74 / 180.0, 41 / 180.0, 56 / 180.0, 9 / 180.0], load.Shares.Select(s => Math.Round(s, 9)).ToArray(),
            new RoundedComparer());
        Assert.Equal((5, 3, 2, 1), (load.BusiestMinute!.Value, load.BusiestRaised, load.BusiestAnswered, load.BusiestTimedOut));
    }

    [Fact]
    public void Pause_CountsTotalsAndRefusals()
    {
        var pause = Time.Pause;
        Assert.Equal((2, 40.0, 20.0, 0.5), (pause.Count, pause.TotalSeconds, pause.MedianSeconds!.Value, pause.ShareWithCard!.Value));
        Assert.Equal([new("AnswerDemandCommand", 1), new KeyValuePair<string, int>("BlessCommand", 1)], pause.RejectedWhilePaused);
    }

    [Fact]
    public void TimePerSpeed_AddsUpToTheRun()
    {
        var speeds = Time.SpeedTimes.ToDictionary(s => s.Speed, s => s.Seconds);
        Assert.Equal(new Dictionary<string, double> { ["Paused"] = 40, ["Normal"] = 280, ["Fast"] = 40 }, speeds);
        Assert.Equal(6.0, Time.RealMinutes);
    }

    [Fact]
    public void Markers_KeepTheirMoment_AndCountTheNext20Seconds()
    {
        var m = Time.Markers;
        Assert.Equal(["tooMuch", "good", "bored"], m.Select(x => x.Marker));
        Assert.Equal((0, 0), (m[0].AnsweredNext20, m[0].TimedOutNext20));
        Assert.Equal((2, 1), (m[2].AnsweredNext20, m[2].TimedOutNext20));
        Assert.Equal(["prayer", "trial"], m[0].OpenKinds);
        Assert.Equal((40.0, 30), (m[0].Chaos, m[0].Population));
    }

    [Fact]
    public void TheMinuteTable_CountsEachRealMinute()
    {
        var rows = Time.Minutes;
        Assert.Equal(6, rows.Count);
        Assert.Equal((1, 1, 0, 1, "Fast", (double?)40), (rows[3].Raised, rows[3].Answered, rows[3].TimedOut, rows[3].Markers, rows[3].Speed, rows[3].Chaos));
        Assert.Equal((1, 1, 1, 0, "Normal", (double?)40), (rows[4].Raised, rows[4].Answered, rows[4].TimedOut, rows[4].Markers, rows[4].Speed, rows[4].Chaos));
        Assert.Equal((3, 2, 1, 2, (double?)60), (rows[5].Raised, rows[5].Answered, rows[5].TimedOut, rows[5].Markers, rows[5].Chaos));
        Assert.Equal((double?)0, rows[0].Chaos);
    }

    [Fact]
    public void EchoesEndAndAnswers_AreCarriedOver()
    {
        var t = Time;
        Assert.Single(t.Echoes);
        Assert.Equal(("reset", true, "Lose"), (t.End!.Reason, t.End.TownLost, t.End.Outcome));
        Assert.Equal((4, 2, (int?)null), (t.Answers!.ThreeCards, t.Answers.Checking, t.Answers.Timeouts));
    }

    [Fact]
    public void TheMarkdown_HasEverySection_AndStrangersAreNotMeasurable()
    {
        var md = PlaytestMarkdown.Render(PlaytestAnalyzer.Analyze([("a.json", PlaytestLog.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "playtest-checks.json")))),
            ("b.json", PlaytestLog.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "playtest-time.json"))))]));

        Assert.Contains("# Across 2 run(s)", md, StringComparison.Ordinal);
        foreach (var heading in new[] { "## 1. Seconds per card", "## 2. Check loop", "## 3. Timeouts", "## 4. Load", "## 5. Pause", "## 6. Speed",
                     "## 7. Markers", "## 8. Echoes seen", "## 9. Minute by minute", "## 10. End-of-run answers" })
        {
            Assert.Contains(heading, md, StringComparison.Ordinal);
        }

        Assert.Contains("**Your median is 5.5 s per card**", md, StringComparison.Ordinal);
        Assert.Contains("not measurable", md, StringComparison.Ordinal);
        Assert.Contains("Three at once was a lot.", md, StringComparison.Ordinal);
        Assert.DoesNotContain(",5 ", md, StringComparison.Ordinal); // invariant decimals
    }

    [Fact]
    public void TheMarkdown_IsTheSameUnderAnotherCulture()
    {
        var run = Time;
        var invariant = PlaytestMarkdown.Render(run);
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("el-GR");
            Assert.Equal(invariant, PlaytestMarkdown.Render(run));
            Assert.Equal("el-GR", System.Globalization.CultureInfo.CurrentCulture.Name);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    private sealed class RoundedComparer : IEqualityComparer<double>
    {
        public bool Equals(double x, double y) => Math.Abs(x - y) < 1e-6;

        public int GetHashCode(double obj) => 0;
    }
}
