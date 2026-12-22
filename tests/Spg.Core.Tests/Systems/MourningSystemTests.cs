using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>Mourning: what a death costs those left behind, how losses add up, and the one visit to the temple.</summary>
public sealed class MourningSystemTests
{
    private static readonly MourningConfig Cfg = TestConfig.Default.Ties.Mourning;
    private readonly TestWorld _w = new(random: new FixedRandom(0.9999));

    private void Kill(params Villager[] dead)
    {
        foreach (var d in dead)
        {
            d.PendingDeath = DeathCause.OldAge;
        }

        DeathSystem.ResolvePendingDeaths(_w.Ctx);
    }

    private Villager Friend(Villager of)
    {
        var f = _w.AddVillager();
        f.Ties.Add(new Tie(of.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
        of.Ties.Add(new Tie(f.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
        return f;
    }

    private void AssertMourns(Villager v, double points, double work)
    {
        Assert.Equal(60 - points, v.Needs.Happiness, 6);
        Assert.Equal(1 - work, MourningSystem.WorkFactor(_w.Ctx, v), 6);
    }

    [Fact]
    public void TheDesignsAmounts_AreConfigured()
    {
        Assert.Equal(new GriefWeightConfig { HappinessLoss = 15, WorkLoss = 0.12, Years = 1 }, Cfg.Close);
        Assert.Equal(new GriefWeightConfig { HappinessLoss = 7.5, WorkLoss = 0.06, Years = 0.5 }, Cfg.Light);
    }

    [Fact]
    public void PartnerAndChild_WeighFull_ParentAndFriendHalf_AndStrangersNothing()
    {
        var (woman, man) = _w.AddCouple(null);
        var mother = _w.AddVillager(ageYears: 50);
        man.MotherId = mother.Id;
        var child = _w.AddVillager(ageYears: 5, setup: v => v.FatherId = man.Id);
        var friend = Friend(man);
        var stranger = _w.AddVillager();
        Kill(man);

        AssertMourns(woman, 15, 0.12);
        AssertMourns(mother, 15, 0.12);
        AssertMourns(child, 7.5, 0.06);
        AssertMourns(friend, 7.5, 0.06);
        AssertMourns(stranger, 0, 0);
        Assert.Equal([Bond.Partner, Bond.Child, Bond.Parent, Bond.Friend],
            new[] { woman, mother, child, friend }.Select(v => Assert.Single(v.Griefs).Bond));
        var mourned = Assert.Single(_w.EventsOf<DeathMourned>());
        Assert.Equal(new[] { woman.Id, mother.Id, child.Id, friend.Id }, mourned.MournerIds);
        Assert.False(stranger.TempleVisitDue);
    }

    [Fact]
    public void SeveralLosses_AddUp_ButNeverPastAPartners()
    {
        var v = _w.AddVillager();
        var friends = Enumerable.Range(0, 3).Select(_ => Friend(v)).ToArray();
        Kill(friends[0]);
        AssertMourns(v, 7.5, 0.06);
        Kill(friends[1]);
        AssertMourns(v, 15, 0.12);
        Kill(friends[2]);
        AssertMourns(v, 15, 0.12);
    }

    [Fact]
    public void AFamilyLostInOneFire_CostsNoMoreThanAPartner()
    {
        var (woman, man) = _w.AddCouple(null);
        var child = _w.AddVillager(ageYears: 5, setup: v => { v.FatherId = man.Id; v.MotherId = woman.Id; });
        Kill(man, child);
        AssertMourns(woman, 15, 0.12);
        Assert.Equal(2, woman.Griefs.Count);
    }

    [Fact]
    public void Happiness_NeverFallsBelowZero()
    {
        var (woman, man) = _w.AddCouple(null);
        woman.Needs.Happiness = 4;
        Kill(man);
        Assert.Equal(0, woman.Needs.Happiness);
    }

    [Theory]
    [InlineData(true, 72)]
    [InlineData(false, 36)]
    public void Mourning_EndsAfterItsYears(bool partner, int hours)
    {
        var (woman, man) = _w.AddCouple(null);
        var mourner = partner ? woman : Friend(man);
        Kill(man);
        _w.State.Tick = hours - 1;
        _w.Run(new MourningSystem());
        Assert.True(MourningSystem.WorkFactor(_w.Ctx, mourner) < 1);
        _w.State.Tick = hours;
        _w.Run(new MourningSystem());
        Assert.Empty(mourner.Griefs);
        Assert.Equal(1, MourningSystem.WorkFactor(_w.Ctx, mourner));
    }

    [Fact]
    public void AMourner_GathersLess()
    {
        double Gathered(bool mourning)
        {
            var w = new TestWorld(random: new FixedRandom(0.5), food: 0);
            var (woman, man) = w.AddCouple(null);
            man.PendingDeath = mourning ? DeathCause.OldAge : null;
            DeathSystem.ResolvePendingDeaths(w.Ctx);
            man.Activity = Activity.Idle;
            woman.Activity = Activity.GatherFood;
            w.Run(new ActivitySystem());
            return w.State.Food;
        }

        Assert.Equal(0.88 * Gathered(false), Gathered(true), 9);
    }

    [Fact]
    public void EachMourner_KneelsAtTheTempleOnce_ByDay_WithoutGainingFaith()
    {
        var (woman, man) = _w.AddCouple(null);
        Kill(man);
        var hours = new List<long>();
        for (_w.State.Tick = 0; _w.State.Tick < 72; _w.State.Tick++)
        {
            woman.PreviousActivity = woman.Activity;
            woman.Activity = Activity.GatherFood;
            _w.Run(new MourningSystem());
            _w.Run(new ActivitySystem());
            if (woman.Activity == Activity.Mourn)
            {
                hours.Add(_w.State.Tick);
                Assert.True(Math.Abs(woman.Tile.Y - _w.Ctx.Layout.Temple.Y) <= 1 && Math.Abs(woman.Tile.X - _w.Ctx.Layout.Temple.X) <= 1);
            }
        }

        var dawn = _w.Config.Time.NightEndHour;
        Assert.Equal(Enumerable.Range(dawn, Cfg.TempleVisitHours).Select(h => (long)h), hours);
        Assert.Equal(0.5, woman.Traits.Faith);
    }

    [Theory]
    [InlineData(Activity.Eat)]
    [InlineData(Activity.Sleep)]
    public void AHungryOrTiredMourner_GoesLater(Activity busy)
    {
        var (woman, man) = _w.AddCouple(null);
        Kill(man);
        _w.SetTime(0, 10);
        woman.Activity = busy;
        _w.Run(new MourningSystem());
        Assert.Equal(busy, woman.Activity);
        Assert.True(woman.TempleVisitDue);
    }

    [Fact]
    public void AMournerAtTheTemple_IsNotJudgedByTheWorshipLaw()
    {
        var w = new TestWorld(random: new FixedRandom(0)); // every break roll succeeds
        w.State.ActiveLaws.Add(WorshipLaw.Key);
        var v = w.AddVillager(setup: x => x.Activity = Activity.Mourn);
        w.SetTime(0, w.Config.Laws.WorshipHour);
        w.Run(new LawComplianceSystem());
        Assert.Equal(0, v.LawsBroken);
        Assert.Equal(Activity.Mourn, v.Activity);
    }

    [Fact]
    public void TheReset_LeavesNobodyToMourn()
    {
        _w.AddCouple(null);
        new ResetCommand().Apply(_w.Ctx);
        Assert.Empty(_w.EventsOf<DeathMourned>());
    }
}
