using Spg.Core.Judgment;
using Spg.Core.Tests.Support;
using Spg.SimRunner;

namespace Spg.Core.Tests.Judgment;

/// <summary>
/// The Verdict judged on whole play styles (the same scripted players as <c>--report verdict</c>): over a handful of
/// seeds each player's target outcome must be the majority.
/// </summary>
public sealed class VerdictTargetsTests
{
    public static TheoryData<string> Players => new(VerdictPlayers.All.Select(p => p.Name));

    [Theory]
    [MemberData(nameof(Players))]
    public void EachPlayStyle_GetsItsTargetOutcome(string name)
    {
        var player = VerdictPlayers.Get(name);
        var outcomes = Enumerable.Range(1, 5).Select(seed => VerdictPlayers.Play(TestConfig.Default, seed, player).Verdict.Outcome).ToList();
        var counts = Enum.GetValues<VerdictOutcome>().ToDictionary(o => o, o => outcomes.Count(x => x == o));
        Assert.True(VerdictReport.OnTarget(player, counts), $"{name}: {string.Join(", ", outcomes)}; target {string.Join("/", player.Targets)}");
    }
}
