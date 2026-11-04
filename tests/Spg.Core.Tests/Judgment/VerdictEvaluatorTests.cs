using Spg.Core.Judgment;

namespace Spg.Core.Tests.Judgment;

public sealed class VerdictEvaluatorTests
{
    private static Verdict Evaluate(JudgmentFixture f) => VerdictEvaluator.CreateDefault(JudgmentFixture.Config).Evaluate(f.Build());

    [Fact]
    public void AbsentGod_WhoEndsALostTown_Wins()
    {
        var f = new JudgmentFixture();
        f.Metrics["averageHappiness"] = 70;
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = 95;
        var v = Evaluate(f);
        Assert.Equal(VerdictOutcome.Win, v.Outcome);
        Assert.Equal("The Benevolent Absent God", v.Title);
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
        Assert.Equal("The Tyrant of the Valley", v.Title);
        Assert.InRange(v.Reasons.Count, 3, 5);
    }

    [Fact]
    public void AmbiguousTitle_NamesWhatHeldTheGodBack_NotTheBestCriterion()
    {
        var f = new JudgmentFixture().Repeat(240, "Bless");
        f.Metrics["averageHappiness"] = 77;
        f.Metrics["endedByReset"] = 1;
        f.Metrics["chaosAtEnd"] = 45;
        var v = Evaluate(f);
        Assert.Equal(VerdictOutcome.Ambiguous, v.Outcome);
        Assert.Equal("The Restless Hand", v.Title);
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

    private sealed class ConstantCriterion(double score) : IVerdictCriterion
    {
        public string Id => "constant";

        public CriterionResult Evaluate(IRunRecord run) => new(Id, score, 1, ["constant"]);
    }
}
