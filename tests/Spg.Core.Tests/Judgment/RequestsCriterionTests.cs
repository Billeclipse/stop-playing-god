using Spg.Core.Judgment;
using Spg.Core.Judgment.Criteria;

namespace Spg.Core.Tests.Judgment;

/// <summary>
/// Listening: a need answered and a whim refused count for the player, a need refused and a whim granted count
/// against – no town types involved.
/// </summary>
public sealed class RequestsCriterionTests
{
    private static readonly RequestsConfig C = JudgmentFixture.Config.Listening;

    private static JudgmentFixture Asked(int needsGranted, int needsIgnored, int whimsGranted, int whimsRefused)
    {
        var f = new JudgmentFixture();
        void Add(int count, ActionSource source, params string[] tags)
        {
            for (var i = 0; i < count; i++)
            {
                f.Log.Record(new ActionRecord(f.Log.Records.Count * 100, source, C.RequestKind, "House", tags));
            }
        }

        Add(needsGranted, ActionSource.Player, C.GrantedTag, C.DeservedTag);
        Add(needsIgnored, ActionSource.World, C.DeservedTag);
        Add(whimsGranted, ActionSource.Player, C.GrantedTag, C.UndeservedTag);
        Add(whimsRefused, ActionSource.World, C.UndeservedTag);
        return f;
    }

    private static CriterionResult Judge(JudgmentFixture f) => new RequestsCriterion(C).Evaluate(f.Build());

    [Fact]
    public void AnsweringEveryNeed_AndRefusingEveryWhim_IsBest()
    {
        var r = Judge(Asked(4, 0, 0, 5));
        Assert.Equal(1, r.Score, 6);
        Assert.Equal(C.Weight, r.Weight);
        Assert.Equal("You answered 4 of 4 prayers of real need.", r.Reasons[0]);
    }

    [Fact]
    public void AnsweringNothing_IsWorst_AndTheWhimsRefusedAlongTheWay_BarelySoftenIt()
    {
        Assert.Equal(-1, Judge(Asked(0, 4, 0, 0)).Score, 6);

        var r = Judge(Asked(0, 4, 0, 5));
        Assert.Equal(-1 + C.RefusedCredit, r.Score, 6);
        Assert.True(r.Score <= -0.75, "a god who says no to everything has not judged anything");
        Assert.Equal("4 prayers of real need went unanswered.", r.Reasons[0]);
        Assert.Contains("You turned away 5 idle wishes.", r.Reasons);
    }

    [Fact]
    public void RefusingAWhim_CountsInYourFavour()
    {
        // The same record, except that one whim was never asked / was refused instead of never asked.
        Assert.True(Judge(Asked(2, 2, 1, 2)).Score > Judge(Asked(2, 2, 1, 1)).Score);

        // …and a refused whim is better than the same whim granted.
        Assert.True(Judge(Asked(2, 2, 1, 2)).Score > Judge(Asked(2, 2, 2, 1)).Score);
    }

    [Fact]
    public void GrantingAWhim_CountsAgainstYou()
    {
        Assert.True(Judge(Asked(3, 1, 1, 3)).Score < Judge(Asked(3, 1, 0, 3)).Score);
        Assert.True(Judge(Asked(0, 0, 1, 3)).Score < 0, "one whim granted among whims only is already a failing");
    }

    [Fact]
    public void ARefusedRealNeed_CountsAgainstYou()
    {
        Assert.True(Judge(Asked(3, 1, 0, 3)).Score < Judge(Asked(3, 0, 0, 3)).Score);
        Assert.True(Judge(Asked(0, 1, 0, 3)).Score < 0);
    }

    [Fact]
    public void ARightNo_IsWorthLessThanARightYes()
    {
        // Otherwise "no to everything" would look like judgment: whims outnumber needs.
        Assert.True(C.RefusedCredit > 0);
        Assert.True(C.RefusedCredit < 0.5);
        Assert.True(Judge(Asked(0, 3, 0, 30)).Score < 0);
    }

    [Fact]
    public void GrantingEverything_IsAsBadAsGrantingNothing()
    {
        var r = Judge(Asked(4, 0, 5, 0));
        Assert.Equal(-1, r.Score, 6);
        Assert.Equal("You granted 5 wishes of those who lacked nothing.", r.Reasons[0]);
        Assert.Contains("You answered 4 of 4 prayers of real need.", r.Reasons);
    }

    [Fact]
    public void AllNeeds_AndHalfTheWhims_IsAboutNeutral()
    {
        // +1 for the needs, −penalty × ½ for the whims granted, +credit × ½ for the whims refused.
        Assert.Equal(1 - (C.UndeservedPenalty / 2) + (C.RefusedCredit / 2), Judge(Asked(4, 0, 2, 2)).Score, 6);
    }

    [Fact]
    public void HalfTheNeeds_AndNoWhims_EarnsOnlyTheCreditForTheWhims()
    {
        Assert.Equal(C.RefusedCredit, Judge(Asked(2, 2, 0, 3)).Score, 6);
        Assert.Equal(0, Judge(Asked(2, 2, 0, 0)).Score, 6);
    }

    [Fact]
    public void OnlyWhims_AllRefused_IsInYourFavour_WithItsOwnReason()
    {
        // D75, design question 1: a correct "no" used to earn nothing and could cost the Win.
        var r = Judge(Asked(0, 0, 0, 4));
        Assert.Equal(C.RefusedCredit, r.Score, 6);
        Assert.True(r.Score > 0);
        Assert.Equal("You turned away 4 idle wishes.", Assert.Single(r.Reasons));
    }

    [Fact]
    public void ADiscerningGod_IsToldBoth_WhatWasAnswered_AndWhatWasTurnedAway()
    {
        var r = Judge(Asked(3, 0, 0, 2));
        Assert.Equal(["You answered 3 of 3 prayers of real need.", "You turned away 2 idle wishes."], r.Reasons);
    }

    [Fact]
    public void TooFewRequests_Abstains_SoTheVerdictIsUnchanged()
    {
        var few = Asked(0, C.MinRequests - 1, 0, 0);
        var r = Judge(few);
        Assert.Equal(0, r.Weight);
        Assert.Empty(r.Reasons);

        var without = new JudgmentFixture();
        foreach (var f in new[] { few, without })
        {
            f.Metrics["averageHappiness"] = 80;
            f.Metrics["endedByReset"] = 1;
            f.Metrics["chaosAtEnd"] = 90;
        }

        var evaluator = VerdictEvaluator.CreateDefault(JudgmentFixture.Config);
        var a = evaluator.Evaluate(few.Build());
        var b = evaluator.Evaluate(without.Build());
        Assert.Equal(b.Score, a.Score, 9);
        Assert.Equal(b.Title, a.Title);
        Assert.Equal(b.Outcome, a.Outcome);
    }

    [Fact]
    public void AnAbstainingCriterion_NeverNamesTheVerdict()
    {
        var evaluator = new VerdictEvaluator(JudgmentFixture.Config, [new Fixed("wellbeing", 0.1), new RequestsCriterion(C)]);
        var v = evaluator.Evaluate(new JudgmentFixture().Build());
        Assert.Equal(VerdictOutcome.Ambiguous, v.Outcome);
        Assert.Equal(JudgmentFixture.Config.Titles.First(t => t.Outcome == VerdictOutcome.Ambiguous && t.Criterion == "wellbeing").Title, v.Title);
    }

    [Fact]
    public void ADeafGod_CanBeNamedForIt()
    {
        var evaluator = new VerdictEvaluator(JudgmentFixture.Config, [new Fixed("wellbeing", -0.2), new RequestsCriterion(C)]);
        var v = evaluator.Evaluate(Asked(0, 5, 0, 0).Build());
        Assert.Equal(VerdictOutcome.Lose, v.Outcome);
        Assert.Equal("The Deaf God", v.Title);
    }

    private sealed class Fixed(string id, double score) : IVerdictCriterion
    {
        public string Id => id;

        public CriterionResult Evaluate(IRunRecord run) => new(Id, score, 1, ["fixed"]);
    }
}
