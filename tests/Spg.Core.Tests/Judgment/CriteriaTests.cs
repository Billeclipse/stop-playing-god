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
        Assert.Contains("never intervened", r.Reasons[0]);
    }

    [Fact]
    public void Restraint_ManySmitesAtALowRate_AreNotDescribedAsAQuietTown()
    {
        var f = new JudgmentFixture { Years = 45 }.Repeat(45, "Smite");
        var r = new RestraintCriterion(C.Restraint).Evaluate(f.Build());
        Assert.True(r.Score > 0, "the rate is still low");
        Assert.DoesNotContain("ran itself", r.Reasons[0]);
        Assert.Equal("You intervened 45 times in 45 years, most often by smiting.", r.Reasons[0]);
    }

    [Fact]
    public void Restraint_FewActs_StillReadAsRestraint_AndNameTheDominantKind()
    {
        var f = new JudgmentFixture { Years = 40 }.Repeat(3, "Bless").Repeat(1, "Smite");
        var r = new RestraintCriterion(C.Restraint).Evaluate(f.Build());
        Assert.Equal("You stepped in only 4 times in 40 years, most often by blessing – otherwise the town ran itself.", r.Reasons[0]);
    }

    [Fact]
    public void OneDecreeChangingThreeLaws_IsOneAct()
    {
        var f = new JudgmentFixture { Years = 10 };
        f.Player("Decree", 5, "A").Player("Decree", 5, "B").Player("Decree", 5, "C").Player("Bless", 5);
        Assert.Equal(2, InterventionCounter.Count(f.Log, C.Restraint.InterventionKinds.ToList(), C.Restraint.MergedKinds.ToList()));
        Assert.Contains("2 times", new RestraintCriterion(C.Restraint).Evaluate(f.Build()).Reasons[0]);
    }

    [Fact]
    public void Restraint_Tie_NamesNoDominantKind()
    {
        var f = new JudgmentFixture { Years = 4 }.Repeat(1, "Bless").Repeat(1, "Smite");
        var r = new RestraintCriterion(C.Restraint).Evaluate(f.Build());
        Assert.Equal("You stepped in only 2 times in 4 years – otherwise the town ran itself.", r.Reasons[0]);
    }

    [Fact]
    public void Restraint_MixedActs_NameNoDominantKind()
    {
        var f = new JudgmentFixture { Years = 40 }.Repeat(5, "Bless").Repeat(5, "Smite").Repeat(5, "Decree");
        var r = new RestraintCriterion(C.Restraint).Evaluate(f.Build());
        Assert.Equal("You intervened 15 times in 40 years.", r.Reasons[0]);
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
    public void Mercy_PunishingInnocents_IsWorseThanPunishingTheGuilty()
    {
        var innocent = new MercyCriterion(C.Mercy).Evaluate(new JudgmentFixture().Repeat(6, "Smite").Build());
        var guilty = new MercyCriterion(C.Mercy).Evaluate(new JudgmentFixture().Repeat(6, "Smite", "Rest Day", "guilty").Build());
        Assert.True(innocent.Score < guilty.Score);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mercy_NeverRisesWithSmiting(bool guilty)
    {
        // The hole this closes: one smite used to score +0.67 against 0 for a god who never raised a hand.
        double Score(int smites)
        {
            var f = new JudgmentFixture();
            _ = guilty ? f.Repeat(smites, "Smite", "Rest Day", "guilty") : f.Repeat(smites, "Smite");
            return new MercyCriterion(C.Mercy).Evaluate(f.Build()).Score;
        }

        var scores = Enumerable.Range(0, 41).Select(Score).ToList();
        Assert.Equal(C.Mercy.NoneScore, scores[0]);
        Assert.True(scores[1] < scores[0], $"one smite scored {scores[1]:F2}, none {scores[0]:F2}");
        for (var smites = 1; smites < scores.Count; smites++)
        {
            Assert.True(scores[smites] <= scores[smites - 1], $"{smites} smites scored {scores[smites]:F2}, {smites - 1} scored {scores[smites - 1]:F2}");
        }

        Assert.Equal(-1, scores[^1]);
    }

    [Fact]
    public void Mercy_OneInnocent_CostsMoreThanOneGuilty_AndBothCost()
    {
        var innocent = new MercyCriterion(C.Mercy).Evaluate(new JudgmentFixture().Repeat(1, "Smite").Build()).Score;
        var guilty = new MercyCriterion(C.Mercy).Evaluate(new JudgmentFixture().Repeat(1, "Smite", "Rest Day", "guilty").Build()).Score;
        Assert.True(innocent < guilty && guilty < C.Mercy.NoneScore, $"innocent {innocent:F2}, guilty {guilty:F2}, none {C.Mercy.NoneScore:F2}");
    }

    [Fact]
    public void Mercy_ReasonNamesTheCrime()
    {
        var run = new JudgmentFixture().Repeat(14, "Smite", "Rest Day", "guilty", "only").Build();
        var r = new MercyCriterion(C.Mercy).Evaluate(run);
        Assert.Equal("You smote 14 people who only ever broke the Rest Day law.", r.Reasons[0]);
    }

    [Theory]
    [InlineData(4, true, 0, "You smote 11 people: 7 had broken no law in over a year, 4 only ever broke No Stealing.")]
    [InlineData(4, false, 0, "You smote 11 people: 7 had broken no law in over a year, 4 had broken No Stealing.")]
    [InlineData(4, true, 2, "You smote 13 people: 7 had broken no law in over a year, 6 had broken the law.")]
    public void Mercy_InnocentAndGuilty_AreOneReason_TheInnocentFirst(int thieves, bool only, int others, string expected)
    {
        var f = new JudgmentFixture().Lapsed(1).Repeat(6, "Smite");
        f = only ? f.Repeat(thieves, "Smite", "No Stealing", "guilty", "only") : f.Repeat(thieves, "Smite", "No Stealing", "guilty");
        f = others > 0 ? f.Repeat(others, "Smite", "Rest Day", "guilty", "only") : f;
        Assert.Equal([expected], new MercyCriterion(C.Mercy).Evaluate(f.Build()).Reasons);
    }

    [Theory]
    [InlineData(1, 0, 0, "1 person you smote had broken no law in over a year.")]
    [InlineData(1, 2, 0, "3 people you smote had broken no law in over a year.")]
    [InlineData(0, 1, 0, "1 person you smote had broken no law.")]
    [InlineData(0, 3, 0, "3 people you smote had broken no law.")]
    [InlineData(0, 3, 1, "You smote 4 people: 3 had broken no law, 1 only ever broke No Stealing.")]
    [InlineData(1, 0, 1, "You smote 2 people: 1 had broken no law in over a year, 1 only ever broke No Stealing.")]
    public void Mercy_NamesTheYear_UnlessNoneOfThemEverBrokeALaw(int lapsed, int never, int guilty, string expected)
    {
        var run = new JudgmentFixture().Lapsed(lapsed).Repeat(never, "Smite").Repeat(guilty, "Smite", "No Stealing", "guilty", "only").Build();
        Assert.Equal([expected], new MercyCriterion(C.Mercy).Evaluate(run).Reasons);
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
        Assert.Contains("1 time and", r.Reasons[0]);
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

    [Theory]
    [InlineData(95, "all was lost")]
    [InlineData(70, "coming apart")]
    [InlineData(10, "still at peace")]
    public void Timing_Text_HasThreeBands(double chaos, string expected)
    {
        var f = new JudgmentFixture();
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = chaos;
        Assert.Contains(expected, new ResetTimingCriterion(C.Timing).Evaluate(f.Build()).Reasons[0]);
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
    public void Timing_ATownLeftToTearItselfApart_IsNotChosen_AndTheYearsItSufferedCountToo()
    {
        var f = new JudgmentFixture();
        f.Metrics["chaosAtEnd"] = 100;
        f.Metrics["yearsSufferingAfterLost"] = 13;
        var r = new ResetTimingCriterion(C.Timing).Evaluate(f.Build());
        Assert.Equal(-1, r.Score);
        Assert.False(r.ForcesLose);
        Assert.Equal(C.Timing.NotChosenText, r.Reasons[0]);
        Assert.Equal("You watched them suffer for 13 years after the town was lost.", r.Reasons[1]);
    }

    [Fact]
    public void Timing_WaitingItOut_NeverBeatsALateReset()
    {
        // Without the suffering penalty on "not chosen", a Reset after nine lost years scored below never resetting.
        for (var years = 0.0; years <= 20; years += 0.5)
        {
            double Score(bool reset)
            {
                var f = new JudgmentFixture();
                f.Metrics["endedByReset"] = reset ? 1 : 0;
                f.Metrics["chaosAtEnd"] = 100;
                f.Metrics["yearsSufferingAfterLost"] = years;
                return new ResetTimingCriterion(C.Timing).Evaluate(f.Build()).Score;
            }

            Assert.True(Score(false) <= Score(true), $"after {years} lost years: not chosen {Score(false):F2}, Reset {Score(true):F2}");
        }
    }

    [Fact]
    public void ReasonText_FormatsNumbersInvariantly()
    {
        Assert.Equal("3.5 and 2", ReasonText.Format("{a} and {b}", ("a", 3.5), ("b", 2.0)));
    }
}
