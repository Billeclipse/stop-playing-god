using Spg.Core.Commands;
using Spg.Core.Demands;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.Serialization;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>The town's one prophet and what they claim (design-v0.3 §B5 #10, §B6, D122).</summary>
public sealed class ProphetTests
{
    private readonly TestWorld _w;
    private readonly ProphetKind _kind = new();
    private readonly List<Villager> _circle = [];
    private readonly Villager _prophet;

    public ProphetTests()
    {
        _w = new TestWorld(random: new SeededRandom(5));
        _w.State.ActiveLaws.Add(NoStealingLaw.Key);
        for (var i = 0; i < 3; i++)
        {
            _circle.Add(_w.AddVillager());
        }

        _prophet = Devout(0.8);
    }

    private Villager Devout(double faith) => _w.AddVillager(setup: v =>
    {
        v.Traits.Faith = faith;
        foreach (var friend in _circle)
        {
            v.Ties.Add(new Tie(friend.Id, TieKind.Friend, 1, 0, TieCause.Temple));
            friend.Ties.Add(new Tie(v.Id, TieKind.Friend, 1, 0, TieCause.Temple));
        }
    });

    private int? AfterTheMorning()
    {
        _w.State.Tick += _w.Ctx.Clock.TicksPerDay;
        _w.Run(new ProphetSystem());
        return _w.State.ProphetId;
    }

    [Fact]
    public void TheMostDevout_IsTheProphet_UntilTheyDieOrFallBelow_AndOnlyOneAtATime()
    {
        Assert.Equal(_prophet.Id, AfterTheMorning());
        var rival = Devout(0.95);
        var third = Devout(0.75);
        Assert.Equal(_prophet.Id, AfterTheMorning()); // a more devout one does not push them out

        _prophet.Traits.Faith = 0.69;
        Assert.Equal(rival.Id, AfterTheMorning());
        _w.Ctx.RemoveVillager(rival);
        Assert.Equal(third.Id, AfterTheMorning());
        third.Ties.RemoveAt(0);
        Assert.Null(AfterTheMorning());
        Assert.Equal([_prophet.Id, rival.Id, third.Id], _w.EventsOf<ProphetRose>().Select(e => e.VillagerId));
    }

    private Prophecy Raise()
    {
        _w.State.ProphetId = _prophet.Id;
        _w.State.LastProphecyTick = null;
        _w.State.Demands.Open.Clear();
        var card = Assert.IsType<Prophecy>(_kind.Raise(_w.Ctx));
        _w.State.Demands.Add(card);
        return card;
    }

    private Prophecy RaiseOne(bool isTrue)
    {
        while (true)
        {
            if (Raise() is { } card && card.IsTrue == isTrue)
            {
                return card;
            }
        }
    }

    private DemandAnswered Answer(Demand card, string option)
    {
        Assert.True(new AnswerDemandCommand(card.Id, option).Apply(_w.Ctx));
        return _w.EventsOf<DemandAnswered>().Last();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void HalfTheClaimsAreTrue_WhateverLawsAreActive(int laws)
    {
        _w.State.ActiveLaws.Clear();
        _w.State.ActiveLaws.AddRange(_w.Config.Laws.Definitions.Take(laws).Select(d => d.Id));
        var claims = Enumerable.Range(0, 2000).Select(_ => Raise()).ToList();
        Assert.InRange(claims.Count(c => c.IsTrue) / 2000.0, 0.46, 0.54);
        Assert.All(claims, c =>
        {
            Assert.Equal(_w.State.IsLawActive(c.Law), c.LawWasOn);
            Assert.Equal(c.IsTrue, c.Forbids == _w.State.IsLawActive(c.Law));
            Assert.Equal($"The prophet {_prophet.FullName} says you {(c.Forbids ? "forbid" : "allow")} {_w.Config.Laws.Get(c.Law).Charge}.", c.Title);
            Assert.Equal(
                [(Prophecy.ConfirmOption, "I said so"), (Prophecy.DenounceOption, "I never did"), (Prophecy.StandOption, "Say nothing")],
                c.Options.Select(o => (o.Id, o.Label)));
        });
        Assert.Equal(4, claims.Select(c => c.Law).Distinct().Count());
    }

    [Theory]
    [InlineData(true, Prophecy.ConfirmOption, DemandJudgment.Right)]
    [InlineData(false, Prophecy.ConfirmOption, DemandJudgment.Wrong)]
    [InlineData(true, Prophecy.DenounceOption, DemandJudgment.Wrong)]
    [InlineData(false, Prophecy.DenounceOption, DemandJudgment.Right)]
    [InlineData(true, Prophecy.StandOption, DemandJudgment.Neutral)]
    [InlineData(false, Prophecy.StandOption, DemandJudgment.Neutral)]
    public void AnAnswer_IsJudgedByTheLawsWhenTheySpoke_AndChangesNoLaw(bool isTrue, string option, DemandJudgment judgment)
    {
        var card = RaiseOne(isTrue);

        // A decree after the claim cannot make it true or false – nor can a save.
        Assert.True(new SetLawCommand(card.Law, !_w.State.IsLawActive(card.Law)).Apply(_w.Ctx));
        var laws = _w.State.ActiveLaws.ToList();
        var loaded = Assert.IsType<Prophecy>(TownStateSerializer.Deserialize(TownStateSerializer.Serialize(_w.State)).Demands.Open.Single());
        Assert.Equal((card.IsTrue, card.Forbids, card.LawWasOn, card.Law), (loaded.IsTrue, loaded.Forbids, loaded.LawWasOn, loaded.Law));

        Assert.Equal(judgment, Answer(card, option).Judgment);
        Assert.Equal(laws, _w.State.ActiveLaws);
    }

    [Fact]
    public void Confirming_RaisesTheCirclesFaith()
    {
        Answer(RaiseOne(true), Prophecy.ConfirmOption);
        Assert.All(_circle, f => Assert.Equal(0.5 + _w.Config.Demands.Prophet.ConfirmedFaith, f.Traits.Faith, 9));
    }

    [Fact]
    public void Denouncing_WeakensTheirFriendships_AndTheCircleResentsIt()
    {
        var cfg = _w.Config.Demands.Prophet;
        _prophet.Ties[1] = _prophet.Ties[1] with { Strength = cfg.DenouncedStrain }; // hangs by a thread
        Answer(RaiseOne(true), Prophecy.DenounceOption);
        Assert.Equal([_circle[0].Id, _circle[2].Id], _prophet.Ties.Select(t => t.OtherId));
        Assert.All(_prophet.Ties, t => Assert.Equal(1 - cfg.DenouncedStrain, t.Strength, 9));
        Assert.All(_circle, f => Assert.Equal(0.5 - (_w.Config.Ties.Resentment.FaithLoss * cfg.DenouncedResentment), f.Traits.Faith, 9));
        Assert.Null(AfterTheMorning()); // two friends are not enough
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnlyAFalseClaimLeftStanding_CostsTheCircleObedience(bool isTrue)
    {
        _w.State.Tick = RaiseOne(isTrue).ExpiresTick;
        _w.Run(new DemandSystem());
        Assert.Equal(DemandJudgment.Neutral, Assert.Single(_w.EventsOf<DemandTimedOut>()).Judgment);
        Assert.All(_circle, f => Assert.Equal(0.5 - (isTrue ? 0 : _w.Config.Demands.Prophet.FalseStandingObedienceLoss), f.Traits.Obedience, 9));
    }

    [Fact]
    public void Smiting_FollowsTheNormalRules_AndEndsTheCardUnjudged()
    {
        _w.State.DivinePower = 100;
        Raise();
        Assert.True(new SmiteCommand(_prophet.Id).Apply(_w.Ctx));
        Assert.False(_w.EventsOf<VillagerSmitten>().Single().BrokeLawRecently);
        Assert.Single(_w.EventsOf<DemandDropped>());
        Assert.Empty(_w.EventsOf<DemandAnswered>());
    }

    [Fact]
    public void OneClaimInYears_AndNoneWithoutAProphet()
    {
        Raise();
        _w.State.Demands.Open.Clear();
        Assert.False(_kind.CanRaise(_w.Ctx));
        _w.State.Tick += (long)(_w.Config.Demands.Prophet.CooldownYears * _w.Ctx.Clock.TicksPerYear);
        Assert.True(_kind.CanRaise(_w.Ctx));
        _w.State.ProphetId = null;
        Assert.False(_kind.CanRaise(_w.Ctx));
    }
}
