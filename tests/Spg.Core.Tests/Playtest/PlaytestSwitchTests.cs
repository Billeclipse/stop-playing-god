using Spg.Playtest;

namespace Spg.Core.Tests.Playtest;

/// <summary>B03 (D102): the playtest log is off unless the launch asks for it; nothing else can turn it on.</summary>
public sealed class PlaytestSwitchTests
{
    [Fact]
    public void APlainLaunch_DoesNotRecord() => Assert.False(PlaytestSwitch.IsOn([]));

    [Fact]
    public void OtherArguments_DoNotRecord() =>
        Assert.False(PlaytestSwitch.IsOn(["--no-archive", "--archive-dir", "runs", "--playtest-logs", "playtest-log"]));

    [Fact]
    public void ThePlaytestLogFlag_Records() => Assert.True(PlaytestSwitch.IsOn(["--no-archive", PlaytestSwitch.OnArgument]));

    [Fact]
    public void TheNoPlaytestLogFlag_StillWorks_AndWinsOverTheOnFlag()
    {
        Assert.False(PlaytestSwitch.IsOn([PlaytestSwitch.OffArgument]));
        Assert.False(PlaytestSwitch.IsOn([PlaytestSwitch.OnArgument, PlaytestSwitch.OffArgument]));
        Assert.False(PlaytestSwitch.IsOn([PlaytestSwitch.OffArgument, PlaytestSwitch.OnArgument]));
    }

    [Fact]
    public void TheFlagsAreTheDocumentedOnes()
    {
        Assert.Equal("--playtest-log", PlaytestSwitch.OnArgument);
        Assert.Equal("--no-playtest-log", PlaytestSwitch.OffArgument);
    }
}
