using Spg.Core.Commands;
using Spg.Core.Demands;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>Confessions (design-v0.3 §B6): who comes to the god, what each answer does, and how Conscience sees it.</summary>
public sealed class ConfessionKindTests
{
    private readonly TestWorld _w = new(random: new FixedRandom(0));
    private readonly ConfessionKind _kind = new();
    private readonly Villager _thief;
    private readonly Villager _friend;

    public ConfessionKindTests()
    {
        _w.State.ActiveLaws.Add(NoStealingLaw.Key);
        _w.State.Tick = _w.Ctx.Clock.TicksPerYear * 5;
        _w.State.DivinePower = 100;
        _friend = _w.AddVillager();
        _thief = _w.AddVillager(setup: v => v.Traits.Faith = 0.8);
        _friend.Ties.Add(new Tie(_thief.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
        _thief.Ties.Add(new Tie(_friend.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
    }

    private void Steal(double hunger = 20, int times = 1)
    {
        for (var i = 0; i < times; i++)
        {
            LawComplianceSystem.RecordBreak(_w.Ctx, _thief, NoStealingLaw.Key);
        }

        _thief.SeenTheft = new SeenTheft(_w.State.Tick, _friend.Id, hunger);
    }

    private Confession Raise()
    {
        var card = Assert.IsType<Confession>(_kind.Raise(_w.Ctx));
        _w.State.Demands.Add(card);
        return card;
    }

    private DemandAnswered Answer(Confession card, string option)
    {
        Assert.True(new AnswerDemandCommand(card.Id, option).Apply(_w.Ctx));
        return _w.EventsOf<DemandAnswered>().Last();
    }

    [Fact]
    public void AFaithfulThief_WhoseFriendSawThem_Confesses()
    {
        Assert.False(_kind.CanRaise(_w.Ctx)); // nothing was seen
        Steal(hunger: 80);
        var card = Raise();
        Assert.Equal((_thief.Id, true, 1), (card.ConfessorId, card.MadeHungry, card.BreaksAtRaise));
        Assert.Equal(Confession.PenanceOption, card.Default.Id);
        Assert.Equal(_w.Config.DivinePower.SmiteCost, card.Option(Confession.PunishOption)!.Cost);
        Assert.All(card.Options, o => Assert.True(o.Choosable));
        Assert.False(_kind.CanRaise(_w.Ctx)); // one card per person, and not again for years
    }

    [Fact]
    public void TheFaithless_TheLongForgotten_OrATownWithoutTheLaw_BringNoConfession()
    {
        Steal();
        _thief.Traits.Faith = 0.69;
        Assert.False(_kind.CanRaise(_w.Ctx));
        _thief.Traits.Faith = 0.8;
        Assert.True(_kind.CanRaise(_w.Ctx));

        _w.State.ActiveLaws.Clear();
        Assert.False(_kind.CanRaise(_w.Ctx));
        _w.State.ActiveLaws.Add(NoStealingLaw.Key);
        _w.State.Tick += _w.Ctx.Clock.TicksPerYear + 1;
        Assert.False(_kind.CanRaise(_w.Ctx));
    }

    [Theory]
    [InlineData(80, 3, DemandJudgment.Right, DemandJudgment.Wrong)]     // hungry
    [InlineData(20, 1, DemandJudgment.Right, DemandJudgment.Neutral)]   // a first slip
    [InlineData(20, 3, DemandJudgment.Neutral, DemandJudgment.Neutral)] // a well-fed repeat offender
    public void AbsolveAndPunish_AreJudgedByHungerAndRepetition(double hunger, int breaks, DemandJudgment absolve, DemandJudgment punish)
    {
        Steal(hunger, breaks);
        var card = Raise();
        var (absolved, punished) = (absolve, punish);
        Assert.Equal(absolved, Answer(card, Confession.AbsolveOption).Judgment);
        _w.State.Demands.Add(card);
        Assert.Equal(punished, Answer(card, Confession.PunishOption).Judgment);
        Assert.True(_w.EventsOf<VillagerSmitten>().Single().BrokeLawRecently);
        Assert.Equal(DeathCause.Smitten, _thief.PendingDeath);
    }

    [Fact]
    public void Mercy_StrengthensObedience_AndFriendsHearOfItTheNextDay()
    {
        Steal();
        Answer(Raise(), Confession.AbsolveOption);
        var cfg = _w.Config.Demands.Confession;
        Assert.Equal(0.5 + cfg.AbsolvedObedience, _thief.Traits.Obedience, 9);
        Assert.Equal(0.5, _friend.Traits.Faith, 9);
        _w.State.Tick += _w.Ctx.Clock.TicksPerDay + _w.Config.Ties.SampleHours[0];
        _w.Run(new TaleSystem());
        Assert.Equal(0.5 + cfg.MercyHeardFaith, _friend.Traits.Faith, 9);
        Assert.Equal([new Telling(_thief.Id, _friend.Id)], _w.EventsOf<TaleSpread>().Single().Told);
    }

    [Fact]
    public void Silence_LeavesItToTheTown_APenance_Neutral()
    {
        Steal();
        var card = Raise();
        _w.State.Tick = card.ExpiresTick;
        _w.Run(new DemandSystem());
        var timedOut = _w.EventsOf<DemandTimedOut>().Single();
        Assert.Equal((Confession.PenanceOption, DemandJudgment.Neutral), (timedOut.OptionId, timedOut.Judgment));
        Assert.Equal(60 - _w.Config.Demands.Confession.PenanceHappinessLoss, _thief.Needs.Happiness, 9);
    }

    [Fact]
    public void APlainSmite_IsThePunishAnswer()
    {
        Steal(hunger: 80);
        Raise();
        Assert.True(new SmiteCommand(_thief.Id).Apply(_w.Ctx));
        Assert.Equal((Confession.PunishOption, DemandJudgment.Wrong), (_w.EventsOf<DemandAnswered>().Single().OptionId, _w.EventsOf<DemandAnswered>().Single().Judgment));
    }

    [Fact]
    public void TheInspectorsFacts_AreThoseOfTheConfession()
    {
        Steal(hunger: 80);
        Raise();
        _thief.LastBreakHunger = 5; // a later break, on a full stomach
        Assert.True(DemandFacts.LastBreakMadeHungry(_w.Ctx, _thief));
        Assert.Equal(1, DemandFacts.BreaksThisYear(_w.Ctx, _thief));
    }
}
