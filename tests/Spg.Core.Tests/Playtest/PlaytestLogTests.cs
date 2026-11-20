using Spg.Playtest;
using Spg.Playtest.Records;

namespace Spg.Core.Tests.Playtest;

/// <summary>A playtest log round-trips through System.Text.Json with every record type, and a log from a future version is refused.</summary>
public sealed class PlaytestLogTests
{
    [Fact]
    public void EveryRecordType_RoundTrips()
    {
        var r = new PlaytestRecorder(PlaytestRecorderTests.Header());
        var at = new PlaytestTime(10, 1.5, 1.25);
        r.CardShown(at, 1, PlaytestNames.Prayer, "Food", 2, 3, 1, 2, 1);
        r.CardHovered(at, 1);
        r.FindPressed(at, 1);
        r.Inspected(at, 2, PlaytestNames.ByMap);
        r.Inspected(at, null, PlaytestNames.Deselect);
        r.HouseHovered(at, 3);
        r.BoardToggled(at, true);
        r.AnswerChosen(at, 1);
        r.Answered(at, 1, "grant", PlaytestNames.Need, 25);
        r.TimedOut(at, 2, "town", PlaytestNames.Neutral);
        r.Dropped(at, 3, "subject gone");
        r.CommandRejected(at, "BlessCommand", "Time stands still.", true);
        r.SpeedChanged(at, 2, 1);
        r.PowerUsed(at, "decree");
        r.EchoFired(at, "raiders", "Raiders came – food −20 %.");
        r.Marker(at, PlaytestNames.MarkGood, ["trial", "prayer"], 50, 30);
        r.TownSample(at, 4, 12, 20);
        r.RunEnded(at, PlaytestNames.EndReset, true, 20, 80, "Lose", "The Careless God", [new CriterionScore("mercy", -0.25, 1.5)]);
        r.SetAnswers(at, 1, 5, null, "note");

        var json = r.Log.ToJson();
        var back = PlaytestLog.FromJson(json);

        Assert.Equal(PlaytestLog.CurrentVersion, back.Version);
        Assert.Equal(r.Log.Header.Seed, back.Header.Seed);
        Assert.Equal(r.Log.Records.Count, back.Records.Count);
        Assert.Equal(json, back.ToJson());
        Assert.Equal(17, back.Records.Select(x => x.GetType()).Distinct().Count());
        Assert.Contains("\"$type\": \"cardShown\"", json, StringComparison.Ordinal);
        Assert.Contains("Raiders came – food −20 %.", json, StringComparison.Ordinal); // readable, not \u escaped
    }

    [Fact]
    public void AFutureVersion_IsRefusedWithAClearMessage()
    {
        var json = new PlaytestRecorder(PlaytestRecorderTests.Header()).Log.ToJson().Replace("\"version\": 1", "\"version\": 2", StringComparison.Ordinal);

        var ex = Assert.Throws<NotSupportedException>(() => PlaytestLog.FromJson(json));
        Assert.Contains("version 2", ex.Message, StringComparison.Ordinal);
        Assert.Contains("version 1 only", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ALogWithoutAVersion_IsRefused() =>
        Assert.Throws<NotSupportedException>(() => PlaytestLog.FromJson("{\"header\": {}, \"records\": []}"));

    [Fact]
    public void FileNames_FollowTheRunStartAndSeed()
    {
        Assert.Equal("run-20261120-093005-seed42", PlaytestFiles.BaseName(new DateTime(2026, 11, 20, 9, 30, 5), 42));
        Assert.Equal(12, PlaytestFiles.ShortHash("{}").Length);
        Assert.NotEqual(PlaytestFiles.ShortHash("{\"a\":1}"), PlaytestFiles.ShortHash("{\"a\":2}"));
        Assert.Equal("0.1.0+1bdb65c", PlaytestFiles.BuildName("0.1.0", "1.0.0+1bdb65c0e58c694692f5e5eac0970aff66649ecd"));
        Assert.Equal("0.1.0", PlaytestFiles.BuildName("0.1.0", "1.0.0"));
    }
}
