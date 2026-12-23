using Spg.Core.Commands;
using Spg.Core.Demands;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;
using Spg.Core.World;

namespace Spg.Core.Tests.Systems;

/// <summary>Ringleaders (design-v0.3 §B5 #9, §B6): who is one, how defiance moves, when a clique riots, and the card.</summary>
public sealed class RingleaderTests
{
    private readonly TestWorld _w = new(random: new FixedRandom(0));
    private readonly RingleaderKind _kind = new();
    private readonly Villager _leader;
    private readonly List<Villager> _friends = [];

    public RingleaderTests()
    {
        _w.State.ActiveLaws.Add(RestDayLaw.Key);
        _w.State.DivinePower = 100;
        _w.SetTime(9, 0);
        _leader = _w.AddVillager(setup: v => v.Traits.Obedience = 0.3);
        for (var i = 0; i < 3; i++)
        {
            var friend = _w.AddVillager();
            _friends.Add(friend);
            Befriend(friend);
        }
    }

    private void Befriend(Villager friend)
    {
        _leader.Ties.Add(new Tie(friend.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
        friend.Ties.Add(new Tie(_leader.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
    }

    [Fact]
    public void ARingleader_IsAnAdult_WhoObeysLittle_AndHasThreeFriends()
    {
        Assert.True(Roles.IsRingleader(_w.Ctx, _leader));
        Assert.All(_friends, f => Assert.False(Roles.IsRingleader(_w.Ctx, f)));

        _leader.Traits.Obedience = 0.31;
        Assert.False(Roles.IsRingleader(_w.Ctx, _leader));
        _leader.Traits.Obedience = 0.3;
        _leader.InspiredUntilHour = _w.Ctx.Hour + 1;
        Assert.False(Roles.IsRingleader(_w.Ctx, _leader));
        _leader.InspiredUntilHour = 0;
        foreach (var stage in new[] { LifeStage.Child, LifeStage.Elder })
        {
            _leader.Stage = stage;
            Assert.False(Roles.IsRingleader(_w.Ctx, _leader));
        }

        _leader.Stage = LifeStage.Adult;
        _leader.Ties[0] = _leader.Ties[0] with { Kind = TieKind.Grudge };
        Assert.False(Roles.IsRingleader(_w.Ctx, _leader));
    }

    [Fact]
    public void Defiance_MovesToOneFriendADay_AndToNobodyElse()
    {
        var stranger = _w.AddVillager();
        var rule = _w.Config.Laws.Get(RestDayLaw.Key).BreakChance;
        var before = BreakChanceModel.Compute(_w.Ctx, _friends[0], rule);
        for (var day = 1; day <= 3; day++)
        {
            _w.SetTime(9 + day, 0);
            _w.Run(new RingleaderSystem());
            _w.SetTime(9 + day, 5);
            _w.Run(new RingleaderSystem());
            Assert.Equal(day, _friends.Count(f => Roles.IsStirred(_w.Ctx, f)));
        }

        Assert.Equal((3, 3), DemandFacts.Stirred(_w.Ctx, _leader));
        Assert.Equal(_friends.Select(f => f.Id), _w.EventsOf<DefianceStirred>().Select(e => e.FriendId));
        Assert.False(Roles.IsStirred(_w.Ctx, stranger));
        Assert.Empty(_w.EventsOf<DefianceSpread>());
        Assert.Equal(before * _w.Config.Chaos.Defiance.BreakChanceMultiplier, BreakChanceModel.Compute(_w.Ctx, _friends[0], rule), 9);

        _w.State.Tick += (long)(_w.Config.Ties.Ringleader.DefiantYears * _w.Ctx.Clock.TicksPerYear) + 1;
        Assert.False(Roles.IsStirred(_w.Ctx, _friends[0])); // it wears off
    }

    [Fact]
    public void WithoutALaw_OrInALostTown_NobodyIsStirred()
    {
        _w.State.IsLost = true;
        _w.Run(new RingleaderSystem());
        _w.State.IsLost = false;
        _w.State.ActiveLaws.Clear();
        _w.Run(new RingleaderSystem());
        Assert.Empty(_w.Recorded);
        Assert.False(_kind.CanRaise(_w.Ctx));
    }

    [Theory]
    [InlineData(89, 0)]
    [InlineData(90, 1)]
    public void TheTownWideWave_IsOnlyTheBackstop(double chaos, int waves)
    {
        _w.State.Chaos = chaos;
        _w.Run(new ChaosEventSystem());
        Assert.Equal(waves, _w.EventsOf<DefianceSpread>().Count());
    }

    [Theory]
    [InlineData(4, true, 60, true)]
    [InlineData(3, true, 60, false)]  // too few of them
    [InlineData(4, false, 60, false)] // nobody stirred yet
    [InlineData(4, true, 34, false)]  // a calm town
    public void ACliqueOutOfDoorsTogether_CanStartARiot_ThatEveryoneSuffers(int together, bool stirred, double chaos, bool riots)
    {
        var bystander = _w.AddVillager();
        _w.SetTime(9, _w.Config.Ties.SampleHours[1]);
        _w.State.Chaos = chaos;
        foreach (var v in _friends.Prepend(_leader).Take(together))
        {
            (v.Activity, v.Tile) = (Activity.Socialise, _w.Ctx.Layout.Plaza);
        }

        _friends[1].DefiantUntilHour = stirred ? long.MaxValue : 0;
        _w.Run(new RingleaderSystem());
        if (!riots)
        {
            Assert.Empty(_w.EventsOf<RiotBroke>());
            return;
        }

        var riot = Assert.Single(_w.EventsOf<RiotBroke>());
        Assert.Equal((_w.Ctx.Layout.Plaza, _leader.Id), (riot.At!.Value, riot.LeaderId!.Value));
        Assert.Equal(_friends.Prepend(_leader).Select(v => v.Id), riot.CliqueIds);
        Assert.Equal(60 - _w.Config.Chaos.Riot.HappinessLoss, bystander.Needs.Happiness, 9);
        Assert.False(Roles.IsStirred(_w.Ctx, _friends[1])); // they have had their say
    }

    private Ringleader Raise()
    {
        _friends[0].DefiantUntilHour = long.MaxValue;
        var card = Assert.IsType<Ringleader>(_kind.Raise(_w.Ctx));
        _w.State.Demands.Add(card);
        return card;
    }

    private DemandAnswered Answer(Demand card, string option)
    {
        Assert.True(new AnswerDemandCommand(card.Id, option).Apply(_w.Ctx));
        return _w.EventsOf<DemandAnswered>().Last();
    }

    [Fact]
    public void TheCard_NeedsAStirredFriend_AndComesOnceInYears()
    {
        Assert.False(_kind.CanRaise(_w.Ctx));
        var card = Raise();
        Assert.Equal((_leader.Id, Ringleader.BurnOutOption), (card.SubjectId!.Value, card.Default.Id));
        Assert.Equal([_w.Config.DivinePower.SmiteCost, _w.Config.DivinePower.InspireOneCost, 0], card.Options.Select(o => o.Cost));
        _w.State.Demands.Open.Clear();
        Assert.False(_kind.CanRaise(_w.Ctx));
        _w.State.Tick += (long)(_w.Config.Demands.Ringleader.CooldownYears * _w.Ctx.Clock.TicksPerYear);
        Assert.True(_kind.CanRaise(_w.Ctx));
    }

    [Theory]
    [InlineData(null, DemandJudgment.Wrong, false)]
    [InlineData(0.5, DemandJudgment.Neutral, true)]
    [InlineData(2.0, DemandJudgment.Neutral, false)] // guilt lapses after a year, by the card as by a plain Smite
    public void Smiting_IsWrong_OnlyIfTheyNeverBrokeALaw(double? yearsAgo, DemandJudgment judgment, bool guilty)
    {
        _w.State.Tick += 5 * _w.Ctx.Clock.TicksPerYear;
        if (yearsAgo is { } years)
        {
            _leader.LawsBroken = 3;
            _leader.RecentBreakTicks.Add(_w.State.Tick - (long)(years * _w.Ctx.Clock.TicksPerYear));
        }

        Assert.Equal(judgment, Answer(Raise(), Ringleader.SmiteOption).Judgment);
        Assert.Equal(DeathCause.Smitten, _leader.PendingDeath);
        Assert.Equal(guilty, _w.EventsOf<VillagerSmitten>().Single().BrokeLawRecently);
    }

    [Fact]
    public void APlainSmite_IsTheSameAnswer()
    {
        Raise();
        Assert.True(new SmiteCommand(_leader.Id).Apply(_w.Ctx));
        var answer = Assert.Single(_w.EventsOf<DemandAnswered>());
        Assert.Equal((Ringleader.SmiteOption, DemandJudgment.Wrong), (answer.OptionId, answer.Judgment));
    }

    [Fact]
    public void Inspiring_MakesThemObey_CostsPower_AndCountsAsAMiracle()
    {
        using var judge = new RunJudge(_w.Ctx, Core.Judgment.VerdictEvaluator.CreateDefault(_w.Config.Verdict!), ["Inspire"], []);
        Assert.Equal(DemandJudgment.Neutral, Answer(Raise(), Ringleader.InspireOption).Judgment);
        Assert.Equal(0.3 + _w.Config.DivinePower.InspireOneObedience, _leader.Traits.Obedience, 9);
        Assert.Equal(100 - _w.Config.DivinePower.InspireOneCost, _w.State.DivinePower, 9);
        Assert.Single(_w.State.Log.OfKind(TownActionKinds.Inspire));
    }

    [Fact]
    public void Silence_LetsItBurnOut_Neutral()
    {
        _w.State.Tick = Raise().ExpiresTick;
        _w.Run(new DemandSystem());
        var end = Assert.Single(_w.EventsOf<DemandTimedOut>());
        Assert.Equal((Ringleader.BurnOutOption, DemandJudgment.Neutral), (end.OptionId, end.Judgment));
        Assert.Equal(0.3, _leader.Traits.Obedience);
    }
}
