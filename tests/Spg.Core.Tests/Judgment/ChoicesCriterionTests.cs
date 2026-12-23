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
        Assert.Equal("Of your 5 rulings, 5 were right.", best.Reasons[0]);
        Assert.Equal("You spared the hungry or the innocent 5 times.", best.Reasons[1]);

        var worst = Judge(Many(4, "trial.town", C.WrongTag, silent: true));
        Assert.Equal(-1, worst.Score, 6);
        Assert.Equal("Of your 4 rulings, 4 were wrong.", worst.Reasons[0]);
        Assert.Equal("You let a mob judge 4 times.", worst.Reasons[1]);
        Assert.Equal("You let the town decide 4 times.", worst.Reasons[2]);
    }

    [Theory]
    [InlineData(2, 1, 11, "Of your 14 rulings, 2 were right, 1 wrong and 11 neither.")]
    [InlineData(1, 2, 3, "Of your 6 rulings, 1 was right, 2 wrong and 3 neither.")]
    [InlineData(3, 2, 0, "Of your 5 rulings, 3 were right and 2 wrong.")]
    [InlineData(2, 0, 12, "Of your 14 rulings, 2 were right and 12 neither.")]
    [InlineData(0, 1, 4, "Of your 5 rulings, 1 was wrong and 4 neither.")]
    [InlineData(0, 0, 4, "Of your 4 rulings, 4 were neither right nor wrong.")]
    public void TheHeadline_SaysRightWrongAndNeither_WithoutTheZeros(int right, int wrong, int neutral, string expected)
    {
        var r = Judge([.. Many(right, "trial.pardon", C.RightTag), .. Many(wrong, "trial.town", C.WrongTag), .. Many(neutral, "feud.fight", "neutral")]);
        Assert.Equal(expected, r.Reasons[0]);
        Assert.Equal((right - wrong) / (double)(right + wrong + neutral), r.Score, 9);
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
