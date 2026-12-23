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

    /// <summary>QA B01: who needs ten seconds to read the facts must be as right as who answers at once.</summary>
    [Fact]
    public void AFactChecker_WhoTakesTenSeconds_IsStillRight_OnTrialsToo()
    {
        var runs = Enumerable.Range(1, 16).AsParallel().Select(seed => VerdictPlayers.Judge(TestConfig.Default, seed, DemandPolicies.FactChecker, VerdictPlayers.LateSeconds, allLaws: true)).ToList();
        var trials = runs.Sum(r => r.TrialsWithRight);
        Assert.True(trials >= 10, $"only {trials} trials to judge by");
        Assert.Equal((runs.Sum(r => r.WithRight), trials), (runs.Sum(r => r.Right), runs.Sum(r => r.TrialsRight))); // the facts stand still, so not one slips
    }
}
