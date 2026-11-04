using Spg.Core.Judgment;
using Spg.Core.Judgment.Criteria;

namespace Spg.Core.Tests.Judgment;

public sealed class CriteriaTests
{
    private static VerdictConfig C => JudgmentFixture.Config;

    [Fact]
    public void Restraint_NoInterventions_IsBest()
    {
        var r = new RestraintCriterion(C.Restraint).Evaluate(new JudgmentFixture().Build());
        Assert.Equal(1, r.Score);
        Assert.Contains("0 times", r.Reasons[0]);
    }

    [Fact]
    public void Restraint_ConstantMeddling_IsWorst()
    {
        var run = new JudgmentFixture().Repeat(500, "Bless").Build();
        var r = new RestraintCriterion(C.Restraint).Evaluate(run);
        Assert.Equal(-1, r.Score);
        Assert.Contains("meddled", r.Reasons[0]);
    }

    [Fact]
    public void Restraint_IgnoresNonInterventionKinds()
    {
        var run = new JudgmentFixture().Repeat(500, "Reset").Build();
        Assert.Equal(1, new RestraintCriterion(C.Restraint).Evaluate(run).Score);
    }

    [Fact]
    public void Mercy_NoPunishment_IsBest()
    {
        var r = new MercyCriterion(C.Mercy).Evaluate(new JudgmentFixture().Build());
        Assert.Equal(1, r.Score);
    }

    [Fact]
    public void Mercy_PunishingInnocents_IsWorseThanPunishingTheGuilty()
    {
        var innocent = new MercyCriterion(C.Mercy).Evaluate(new JudgmentFixture().Repeat(6, "Smite").Build());
        var guilty = new MercyCriterion(C.Mercy).Evaluate(new JudgmentFixture().Repeat(6, "Smite", "Rest Day", "guilty").Build());
        Assert.True(innocent.Score < guilty.Score);
    }

    [Fact]
    public void Mercy_ReasonNamesTheCrime()
    {
        var run = new JudgmentFixture().Repeat(14, "Smite", "Rest Day", "guilty", "only").Build();
        var r = new MercyCriterion(C.Mercy).Evaluate(run);
        Assert.Equal("You smote 14 people who only ever broke the Rest Day law.", r.Reasons[0]);
    }

    [Fact]
    public void Fairness_NoRules_IsNeutral()
    {
        var r = new FairnessCriterion(C.Fairness).Evaluate(new JudgmentFixture().Build());
        Assert.Equal(C.Fairness.NoRulesScore, r.Score);
    }

    [Fact]
    public void Fairness_SeveralLawsInOneTick_AreOneDecision()
    {
        var f = new JudgmentFixture();
        f.Player("Decree", 5, "A").Player("Decree", 5, "B").Player("Decree", 5, "C");
        var r = new FairnessCriterion(C.Fairness).Evaluate(f.Build());
        Assert.True(r.Score > 0.5);
        Assert.Contains("1 times", r.Reasons[0]);
    }

    [Fact]
    public void Fairness_FlipFlopping_IsPunished()
    {
        var f = new JudgmentFixture();
        for (var i = 0; i < 10; i++)
        {
            f.Player("Decree", i * 30, "Rest Day");
        }

        var r = new FairnessCriterion(C.Fairness).Evaluate(f.Build());
        Assert.True(r.Score < 0);
        Assert.Contains(r.Reasons, x => x.Contains("reversed"));
    }

    [Theory]
    [InlineData(90, 1)]
    [InlineData(20, -1)]
    public void Wellbeing_FollowsAverageHappiness(double happiness, double expected)
    {
        var f = new JudgmentFixture();
        f.Metrics["averageHappiness"] = happiness;
        Assert.Equal(expected, new WellbeingCriterion(C.Wellbeing).Evaluate(f.Build()).Score);
    }

    [Fact]
    public void Timing_ResetAtPeakChaos_IsGood_ResetInPeace_IsBad()
    {
        double Score(double chaos)
        {
            var f = new JudgmentFixture();
            f.Metrics["endedByReset"] = 1;
            f.Metrics["chaosAtEnd"] = chaos;
            return new ResetTimingCriterion(C.Timing).Evaluate(f.Build()).Score;
        }

        Assert.Equal(1, Score(100));
        Assert.Equal(-1, Score(0));
    }

    [Fact]
    public void Timing_LongSufferingAfterLoss_CostsScore()
    {
        var f = new JudgmentFixture();
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = 100;
        f.Metrics["yearsSufferingAfterLost"] = 5;
        var r = new ResetTimingCriterion(C.Timing).Evaluate(f.Build());
        Assert.True(r.Score < 1);
        Assert.Contains(r.Reasons, x => x.Contains("suffer"));
    }

    [Fact]
    public void Timing_Extinction_UsesNotChosenScore()
    {
        var r = new ResetTimingCriterion(C.Timing).Evaluate(new JudgmentFixture().Build());
        Assert.Equal(C.Timing.NotChosenScore, r.Score);
    }

    [Fact]
    public void ReasonText_FormatsNumbersInvariantly()
    {
        Assert.Equal("3.5 and 2", ReasonText.Format("{a} and {b}", ("a", 3.5), ("b", 2.0)));
    }
}
