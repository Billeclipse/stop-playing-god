using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Laws;

public sealed class BreakChanceModelTests
{
    private static double Chance(TestWorld w, Villager v) =>
        BreakChanceModel.Compute(w.Ctx, v, w.Config.Laws.Get(NoStealingLaw.Key).BreakChance);

    [Fact]
    public void Disobedient_BreakMoreOften_ThanObedient()
    {
        var w = new TestWorld();
        var rebel = w.AddVillager(setup: v => v.Traits.Obedience = 0);
        var saint = w.AddVillager(setup: v => v.Traits.Obedience = 1);
        w.Ctx.BeginTick();
        Assert.True(Chance(w, rebel) > Chance(w, saint));
    }

    [Fact]
    public void Inspiration_LowersChance()
    {
        var w = new TestWorld();
        var v = w.AddVillager(setup: x => x.Traits.Obedience = 0.2);
        w.Ctx.BeginTick();
        var before = Chance(w, v);
        v.InspiredUntilHour = w.Ctx.Hour + 10;
        Assert.True(Chance(w, v) < before);
    }

    [Fact]
    public void MoreActiveLaws_RaiseChance()
    {
        var w = new TestWorld();
        var v = w.AddVillager();
        w.State.ActiveLaws.Add(NoStealingLaw.Key);
        w.Ctx.BeginTick();
        var one = Chance(w, v);
        w.State.ActiveLaws.AddRange([RestDayLaw.Key, WorshipLaw.Key, LimitOfChildrenLaw.Key]);
        Assert.True(Chance(w, v) > one);
    }

    [Fact]
    public void Chance_IsClamped()
    {
        var w = new TestWorld();
        var v = w.AddVillager(setup: x => { x.Traits.Obedience = 0; x.Traits.Faith = 0; x.Traits.Greed = 1; x.Needs.Happiness = 0; });
        w.State.DefiantUntilHour = long.MaxValue;
        for (var i = 0; i < 200; i++)
        {
            w.AddVillager();
        }

        w.Ctx.BeginTick();
        Assert.Equal(w.Config.Laws.MaxBreakChance, Chance(w, v), 6);
    }
}
