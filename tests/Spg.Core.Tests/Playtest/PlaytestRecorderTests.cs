using Spg.Playtest;
using Spg.Playtest.Records;

namespace Spg.Core.Tests.Playtest;

/// <summary>
/// The playtest recorder (docs/decisions.md D88): plain calls in, records out – the host's moment on every record,
/// duplicates folded, nothing after the end but the answers, and no clock of its own.
/// </summary>
public sealed class PlaytestRecorderTests
{
    internal static PlaytestHeader Header(long seed = 7) => new()
    {
        Build = "test", Seed = seed, StartSpeed = 1, WindowWidth = 1280, WindowHeight = 720, StartedLocal = "2026-11-20T10:00:00",
        ConfigHashes = new() { ["balance.json"] = "abc" }, TicksPerSecondAt1x = 7, TicksPerYear = 72,
        Speeds = [0.75, 1, 2, 4], SpeedNames = ["Slow", "Normal", "Fast", "Fastest"],
    };

    private static PlaytestTime At(double seconds, double? unpaused = null) => new((long)(seconds * 7), seconds, unpaused ?? seconds);

    [Fact]
    public void AScriptedSequence_GivesTheExpectedRecords()
    {
        var r = new PlaytestRecorder(Header());
        r.CardShown(At(1), 4, PlaytestNames.Trial, null, 12, 3, 0, 1, 1);
        r.CardHovered(At(2), 4);
        r.FindPressed(At(3), 4);
        r.Inspected(At(3), 12, PlaytestNames.ByFind);
        r.HouseHovered(At(4), 3);
        r.BoardToggled(At(5), open: true);
        r.AnswerChosen(At(6), 4);
        r.Answered(At(6.2), 4, "pardon", PlaytestNames.Right, 0);
        r.SpeedChanged(At(7), 0, cardsOpen: 0);
        r.CommandRejected(At(8, 7), "BlessCommand", "Time stands still.", paused: true);
        r.Marker(At(9, 7), PlaytestNames.MarkTooMuch, [PlaytestNames.Prayer], 41.26, 30);
        r.PowerUsed(At(10, 7), "bless");
        r.EchoFired(At(11, 7), "pardon", "Tom stole again.");
        r.TownSample(At(12, 7), 3, 12.04, 31);
        r.RunEnded(At(60, 50), PlaytestNames.EndReset, townLost: false, 12.3456, 40, "Win", "The Wise Judge", [new CriterionScore("conscience", 0.5, 2)]);

        var types = r.Log.Records.Select(x => x.GetType().Name).ToList();
        Assert.Equal(
            ["CardShownRecord", "CardHoveredRecord", "FindPressedRecord", "InspectedRecord", "HouseHoveredRecord", "BoardToggledRecord",
             "AnsweredRecord", "SpeedChangedRecord", "CommandRejectedRecord", "MarkerRecord", "PowerUsedRecord", "EchoFiredRecord",
             "TownSampleRecord", "RunEndedRecord"],
            types);

        var answer = r.Log.Records.OfType<AnsweredRecord>().Single();
        Assert.Equal(6, answer.Wall); // stamped with the click, not the landing
        Assert.Equal((long)(6.2 * 7), answer.LandedTick);
        var speed = r.Log.Records.OfType<SpeedChangedRecord>().Single();
        Assert.Equal((0.0, 1.0), (speed.Speed, speed.PreviousSpeed));
        var marker = r.Log.Records.OfType<MarkerRecord>().Single();
        Assert.Equal((41.3, 0.0, 7.0), (marker.Chaos, marker.Speed, marker.Unpaused));
        var end = r.Log.Records.OfType<RunEndedRecord>().Single();
        Assert.Equal((1.0, 12.35, "Win"), (end.RealMinutes, end.Years, end.Outcome));
        Assert.True(r.Ended);
    }

    [Fact]
    public void ACardIsHoveredOnce_AndRepeatsOfTheSameHouseOrSpeedAreFolded()
    {
        var r = new PlaytestRecorder(Header());
        r.CardHovered(At(1), 1);
        r.CardHovered(At(2), 1);
        r.CardHovered(At(3), 2);
        r.HouseHovered(At(4), null); // nothing was hovered before either
        r.HouseHovered(At(5), 8);
        r.HouseHovered(At(6), 8);
        r.HouseHovered(At(7), null);
        r.SpeedChanged(At(8), 1, 0); // the start speed
        r.SpeedChanged(At(9), 2, 0);
        r.SpeedChanged(At(10), 2, 0);

        Assert.Equal([1, 2], r.Log.Records.OfType<CardHoveredRecord>().Select(h => h.DemandId));
        Assert.Equal([8, (int?)null], r.Log.Records.OfType<HouseHoveredRecord>().Select(h => h.HouseId));
        Assert.Single(r.Log.Records.OfType<SpeedChangedRecord>());
    }

    [Fact]
    public void ARefusedAnswer_IsNotADecision_AndALandingWithoutAClickIsStampedWhenItLands()
    {
        var r = new PlaytestRecorder(Header());
        r.AnswerChosen(At(5), 3);
        r.CommandRejected(At(5.1), "AnswerDemandCommand", "Not enough Divine Power.", paused: false);
        r.Answered(At(9), 3, "punish", PlaytestNames.Neutral, 10); // e.g. a plain Smite of the accused

        Assert.Equal(9, r.Log.Records.OfType<AnsweredRecord>().Single().Wall);
    }

    [Fact]
    public void AfterTheEnd_OnlyTheAnswersAreTaken_AndSavingAgainReplacesThem()
    {
        var r = new PlaytestRecorder(Header());
        r.RunEnded(At(10), PlaytestNames.EndQuit, false, 1, 2, null, null, null);
        r.RunEnded(At(11), PlaytestNames.EndReset, false, 1, 2, "Win", "x", null);
        r.CardShown(At(12), 1, PlaytestNames.Prayer, "Food", 1, 1, 0, 1, 1);
        r.SetAnswers(At(13), 3, null, 5, "  first  ");
        r.SetAnswers(At(14), 4, 2, null, "second");

        Assert.Equal(PlaytestNames.EndQuit, r.Log.Records.OfType<RunEndedRecord>().Single().Reason);
        Assert.Empty(r.Log.Records.OfType<CardShownRecord>());
        var answers = r.Log.Records.OfType<EndAnswersRecord>().Single();
        Assert.Equal((4, 2, (int?)null, "second"), (answers.ThreeCards, answers.Checking, answers.Timeouts, answers.Note));
        Assert.Throws<ArgumentOutOfRangeException>(() => r.SetAnswers(At(15), 6, null, null, null));
    }

    [Fact]
    public void TheSameCalls_GiveTheSameLog()
    {
        static string Play()
        {
            var r = new PlaytestRecorder(Header());
            r.CardShown(At(1), 1, PlaytestNames.Prayer, "House", 2, 3, 0, 1, 1);
            r.AnswerChosen(At(2.5), 1);
            r.Answered(At(2.6), 1, "grant", PlaytestNames.Need, 30);
            r.RunEnded(At(3), PlaytestNames.EndReset, false, 1, 2, "Win", "t", null);
            return r.Log.ToJson();
        }

        Assert.Equal(Play(), Play());
    }

    /// <summary>The recorder never reads a clock: the host passes every moment in (a source check over Spg.Playtest).</summary>
    [Fact]
    public void ThePlaytestLibrary_NeverReadsAClock()
    {
        var root = RepoRoot();
        var sources = Directory.GetFiles(Path.Combine(root, "src", "Spg.Playtest"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
        string[] clocks = ["DateTime.Now", "DateTime.UtcNow", "DateTime.Today", "DateTimeOffset.Now", "DateTimeOffset.UtcNow", "Stopwatch", "Environment.TickCount", "TimeProvider"];
        var hits = sources.SelectMany(f => clocks.Where(c => File.ReadAllText(f).Contains(c, StringComparison.Ordinal)).Select(c => $"{Path.GetFileName(f)}: {c}")).ToList();
        Assert.True(hits.Count == 0, string.Join(", ", hits));
    }

    internal static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "StopPlayingGod.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("StopPlayingGod.sln not found above " + AppContext.BaseDirectory);
    }
}
