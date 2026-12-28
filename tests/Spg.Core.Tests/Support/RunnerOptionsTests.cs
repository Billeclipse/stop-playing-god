using Spg.SimRunner;

namespace Spg.Core.Tests.Support;

/// <summary>A mistyped report must not quietly run the default table instead.</summary>
public sealed class RunnerOptionsTests
{
    [Fact]
    public void AnUnknownReport_IsRefusedWithTheValidOnes_AndExitCode2()
    {
        string[] args = ["--report", "verdct"];
        var error = Assert.Throws<ArgumentException>(() => RunnerOptions.Parse(args));
        Assert.Contains("'verdct'", error.Message, StringComparison.Ordinal);
        Assert.All(RunnerOptions.Reports, name => Assert.Contains(name, error.Message, StringComparison.Ordinal));
        Assert.Equal(2, typeof(RunnerOptions).Assembly.EntryPoint!.Invoke(null, [args]));
    }

    [Fact]
    public void EveryReport_IsAccepted_InAnyCase() =>
        Assert.All(RunnerOptions.Reports, name => Assert.Equal(name.ToUpperInvariant(), RunnerOptions.Parse(["--report", name.ToUpperInvariant()]).Report));
}
