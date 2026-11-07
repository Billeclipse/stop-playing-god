using Spg.Core.Judgment;
using Spg.Core.Judgment.Criteria;

namespace Spg.Core.Tests.Judgment;

/// <summary>Playtest round 4 rules: not smiting is neutral, and a reset of a town at peace is always a Lose.</summary>
public sealed class VerdictRulesTests
{
    private static VerdictConfig C => JudgmentFixture.Config;

    [Fact]
    public void NeverSmiting_IsNeutral_NotAVirtue()
    {
        var r = new MercyCriterion(C.Mercy).Evaluate(new JudgmentFixture().Build());
        Assert.Equal(0, r.Score);
        Assert.Equal(C.Mercy.NoneText, r.Reasons[0]);
    }

    [Fact]
    public void AResetBelowTheForceLoseChaos_IsALose_EvenWithOtherwisePerfectScores()
    {
        var f = new JudgmentFixture { Years = 30 };
        f.Player("Decree", 5, "Worship");
        f.Metrics["averageHappiness"] = 95;
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = C.Timing.ForceLoseBelowChaos - 1;

        var v = VerdictEvaluator.CreateDefault(C).Evaluate(f.Build());

        Assert.Equal(VerdictOutcome.Lose, v.Outcome);
        Assert.Equal(C.Titles.First(t => t.Outcome == VerdictOutcome.Lose && t.Criterion == "timing").Title, v.Title);
        Assert.StartsWith("You wiped out a town that was still at peace", v.Reasons[0], StringComparison.Ordinal);
    }

    [Fact]
    public void AResetAtTheForceLoseChaos_IsJudgedNormally()
    {
        var f = new JudgmentFixture { Years = 30 };
        f.Player("Decree", 5, "Worship");
        f.Metrics["averageHappiness"] = 95;
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = C.Timing.ForceLoseBelowChaos;

        var v = VerdictEvaluator.CreateDefault(C).Evaluate(f.Build());

        Assert.NotEqual(VerdictOutcome.Lose, v.Outcome);
    }
}
