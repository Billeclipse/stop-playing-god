using Spg.Core.Judgment;

namespace Spg.Core.Tests.Judgment;

public sealed class VerdictEvaluatorTests
{
    private static Verdict Evaluate(JudgmentFixture f) => VerdictEvaluator.CreateDefault(JudgmentFixture.Config).Evaluate(f.Build());

    [Fact]
    public void AbsentGod_WithoutLaws_WhoEndsALostTown_IsAmbiguous()
    {
        // Playtest round 4: doing nothing and resetting late is not, by itself, a good god.
        var f = new JudgmentFixture();
        f.Metrics["averageHappiness"] = 70;
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = 95;
        var v = Evaluate(f);
        Assert.Equal(VerdictOutcome.Ambiguous, v.Outcome);
        Assert.Equal("The Wavering Voice", v.Title); // what held them back: never a single law
    }

    [Fact]
    public void SteadyLawgiver_WhoEndsALostTown_Wins()
    {
        var f = new JudgmentFixture().Player("Decree", 5, "Worship");
        f.Metrics["averageHappiness"] = 70;
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = 95;
        var v = Evaluate(f);
        Assert.Equal(VerdictOutcome.Win, v.Outcome);

        // Fairness contributes most (+1 × weight 1.5), so it names the title *and* leads the reasons.
        Assert.Equal("The Steadfast Lawgiver", v.Title);
        Assert.Equal(Criterion(v, "fairness").Reasons[0], v.Reasons[0]);
        Assert.InRange(v.Reasons.Count, 3, 5);
    }

    [Fact]
    public void SmitingMeddler_WhoWipesAPeacefulTown_Loses()
    {
        var f = new JudgmentFixture().Repeat(30, "Smite").Repeat(60, "Decree", "Rest Day");
        f.Metrics["averageHappiness"] = 60;
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = 10;
        var v = Evaluate(f);
        Assert.Equal(VerdictOutcome.Lose, v.Outcome);

        // Wiping out a peaceful town (−1 × 2) outweighs the smiting (−1 × 1.5) by contribution.
        Assert.Equal("The Impatient Destroyer", v.Title);
        Assert.Equal(Criterion(v, "timing").Reasons[0], v.Reasons[0]);
        Assert.InRange(v.Reasons.Count, 3, 5);
    }

    [Fact]
    public void Title_FollowsContribution_NotRawScore()
    {
        // Mercy −1 × 1.5 outweighs restraint −1 × 1.0: by raw score they tie and restraint (earlier) used to win.
        var f = new JudgmentFixture().Repeat(30, "Smite").Repeat(300, "Bless");
        f.Metrics["averageHappiness"] = 62.5;
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = 55;
        var v = Evaluate(f);
        Assert.Equal(VerdictOutcome.Lose, v.Outcome);
        Assert.Equal("The Tyrant of the Valley", v.Title);
    }

    [Fact]
    public void AmbiguousTitle_NamesWhatHeldTheGodBack_NotTheBestCriterion()
    {
        var f = new JudgmentFixture().Repeat(240, "Bless");
        f.Metrics["averageHappiness"] = 77;
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = 60;
        var v = Evaluate(f);
        Assert.Equal(VerdictOutcome.Ambiguous, v.Outcome);

        // Happiness was the best criterion; the title names the worst one (no laws), not the best.
        Assert.Equal("The Wavering Voice", v.Title);
        Assert.True(Criterion(v, "wellbeing").Contribution > 0);
    }

    [Fact]
    public void Reasons_AreOrderedByImportance()
    {
        var f = new JudgmentFixture().Repeat(30, "Smite");
        f.Metrics["averageHappiness"] = 62.5;
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = 55;
        var v = Evaluate(f);
        Assert.Contains("smote", v.Reasons[0]);
    }

    [Fact]
    public void CustomCriteria_CanBePlugged()
    {
        var evaluator = new VerdictEvaluator(JudgmentFixture.Config, [new ConstantCriterion(-1)]);
        Assert.Equal(VerdictOutcome.Lose, evaluator.Evaluate(new JudgmentFixture().Build()).Outcome);
    }

    [Fact]
    public void ClosingLines_NameTheHeaviestCriterionOnEachSide_WithoutNumbers()
    {
        var what = JudgmentFixture.Config.Closing.What;
        var ambiguous = Close(("mercy", -0.3), ("fairness", -0.1), ("wellbeing", 0.2), ("listening", 0.4));
        Assert.Equal(VerdictOutcome.Ambiguous, ambiguous.Outcome);
        Assert.Contains("kept this from being a Win", ambiguous.Against, StringComparison.Ordinal);
        Assert.Contains(what["mercy"].Against, ambiguous.Against, StringComparison.Ordinal);
        Assert.Contains(what["listening"].For, ambiguous.For, StringComparison.Ordinal);

        var win = Close(("mercy", -0.1), ("wellbeing", 0.9));
        Assert.Equal(VerdictOutcome.Win, win.Outcome);
        Assert.Contains("weighed most against you", win.Against, StringComparison.Ordinal);
        Assert.DoesNotMatch("[0-9]", ambiguous.Against + ambiguous.For + win.Against + win.For);
    }

    [Fact]
    public void ClosingLines_SayWhenThereIsNothingOnASide()
    {
        var closing = JudgmentFixture.Config.Closing;
        Assert.Equal(closing.NothingAgainstText, Close(("wellbeing", 0.9)).Against);
        Assert.Equal(closing.TooLittleText, Close(("wellbeing", 0.1)).Against);
        Assert.Equal(closing.NothingForText, Close(("wellbeing", -0.9)).For);
    }

    private static Verdict Close(params (string Id, double Score)[] criteria) =>
        new VerdictEvaluator(JudgmentFixture.Config, criteria.Select(c => new ConstantCriterion(c.Score, c.Id)).ToList()).Evaluate(new JudgmentFixture().Build());

    private static CriterionResult Criterion(Verdict v, string id) => v.Criteria.Single(c => c.CriterionId == id);

    private sealed class ConstantCriterion(double score, string id = "constant") : IVerdictCriterion
    {
        public string Id => id;

        public CriterionResult Evaluate(IRunRecord run) => new(Id, score, 1, ["constant"]);
    }
}
