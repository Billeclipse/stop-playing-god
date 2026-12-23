using Spg.Core.Judgment;
using Spg.Core.Judgment.Criteria;

namespace Spg.Core.Tests.Judgment;

/// <summary>Conscience: right and wrong choices, silence judged like an answer, abstaining below the minimum – no town types.</summary>
public sealed class ChoicesCriterionTests
{
    private static readonly ChoicesConfig C = JudgmentFixture.Config.Conscience;

    private static CriterionResult Judge(params (string Subject, string Tag, bool Silent)[] choices)
    {
        var f = new JudgmentFixture();
        foreach (var (subject, tag, silent) in choices)
        {
            var tags = silent ? new[] { tag, C.SilentTag } : new[] { tag };
            f.Log.Record(new ActionRecord(f.Log.Records.Count * 100, silent ? ActionSource.World : ActionSource.Player, C.ChoiceKind, subject, tags));
        }

        return new ChoicesCriterion(C).Evaluate(f.Build());
    }

    private static (string, string, bool)[] Many(int count, string subject, string tag, bool silent = false) =>
        Enumerable.Repeat((subject, tag, silent), count).ToArray();

    [Fact]
    public void AllRight_IsBest_AllWrong_IsWorst()
    {
        var best = Judge(Many(5, "trial.pardon", C.RightTag));
        Assert.Equal(1, best.Score, 6);
        Assert.Equal(C.Weight, best.Weight);
        Assert.Equal("You weighed 5 of 5 cases well.", best.Reasons[0]);
        Assert.Equal("You spared the hungry or the innocent 5 times.", best.Reasons[1]);

        var worst = Judge(Many(4, "trial.town", C.WrongTag, silent: true));
        Assert.Equal(-1, worst.Score, 6);
        Assert.Equal("4 of your 4 rulings fell on the wrong side.", worst.Reasons[0]);
        Assert.Equal("You let a mob judge 4 times.", worst.Reasons[1]);
        Assert.Equal("You let the town decide 4 times.", worst.Reasons[2]);
    }

    [Fact]
    public void NeutralChoices_DiluteTheScore()
    {
        var r = Judge([.. Many(2, "trial.pardon", C.RightTag), .. Many(2, "trial.town", "neutral")]);
        Assert.Equal(0.5, r.Score, 6);
    }

    [Fact]
    public void Silence_IsJudgedByItsTag_LikeAnyAnswer()
    {
        var spoken = Judge(Many(4, "strangers.turnAway", C.WrongTag));
        var silent = Judge(Many(4, "strangers.turnAway", C.WrongTag, silent: true));
        Assert.Equal(spoken.Score, silent.Score, 6);
    }

    [Fact]
    public void BelowTheMinimum_ItAbstains()
    {
        var r = Judge(Many(C.MinChoices - 1, "trial.pardon", C.WrongTag));
        Assert.Equal(0, r.Weight);
        Assert.Empty(r.Reasons);
    }
}
