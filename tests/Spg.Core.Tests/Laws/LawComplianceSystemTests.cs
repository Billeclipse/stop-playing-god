using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Laws;

public sealed class LawComplianceSystemTests
{
    private const double AlwaysBreak = 0;
    private const double AlwaysObey = 0.9999;

    private static TestWorld World(double roll, params LawId[] laws)
    {
        var w = new TestWorld(random: new FixedRandom(roll));
        w.State.ActiveLaws.AddRange(laws);
        return w;
    }

    [Fact]
    public void NoStealing_Obeyed_TurnsTheftIntoAMeal()
    {
        var w = World(AlwaysObey, LawId.NoStealing);
        var v = w.AddVillager(setup: x => x.Activity = Activity.StealFood);
        w.Run(new LawComplianceSystem());
        Assert.Equal(Activity.Eat, v.Activity);
        Assert.Empty(w.EventsOf<LawBroken>());
    }

    [Fact]
    public void NoStealing_Broken_KeepsTheft_AndRecordsIt()
    {
        var w = World(AlwaysBreak, LawId.NoStealing);
        var v = w.AddVillager(setup: x => x.Activity = Activity.StealFood);
        w.Run(new LawComplianceSystem());
        Assert.Equal(Activity.StealFood, v.Activity);
        var e = Assert.Single(w.EventsOf<LawBroken>());
        Assert.Equal(LawId.NoStealing, e.Law);
        Assert.Equal(1, v.LawsBroken);
        Assert.Equal(1, w.State.Stats.LawsBroken);
        Assert.True(w.State.LawBreakPressure > 0);
    }

    [Fact]
    public void InactiveLaw_IsIgnored()
    {
        var w = World(AlwaysBreak);
        var v = w.AddVillager(setup: x => x.Activity = Activity.StealFood);
        w.Run(new LawComplianceSystem());
        Assert.Empty(w.EventsOf<LawBroken>());
        Assert.Equal(Activity.StealFood, v.Activity);
    }

    [Fact]
    public void Worship_Obeyed_AtWorshipHour()
    {
        var w = World(AlwaysObey, LawId.Worship);
        w.SetTime(0, w.Config.Laws.WorshipHour);
        var v = w.AddVillager(setup: x => x.Activity = Activity.GatherFood);
        var sleeper = w.AddVillager(setup: x => x.Activity = Activity.Sleep);
        w.Run(new LawComplianceSystem());
        Assert.Equal(Activity.Worship, v.Activity);
        Assert.Equal(Activity.Sleep, sleeper.Activity);
    }

    [Fact]
    public void Worship_NotRelevant_AtOtherHours()
    {
        var w = World(AlwaysBreak, LawId.Worship);
        w.SetTime(0, (w.Config.Laws.WorshipHour + 5) % 24);
        w.AddVillager(setup: x => x.Activity = Activity.GatherFood);
        w.Run(new LawComplianceSystem());
        Assert.Empty(w.EventsOf<LawBroken>());
    }

    [Fact]
    public void LimitOfChildren_Obeyed_StopsCoupleAtLimit()
    {
        var w = World(AlwaysObey, LawId.LimitOfChildren);
        var (woman, man) = w.AddCouple(w.AddHouse().Id);
        woman.ChildrenWithPartner = w.Config.Laws.ChildLimit;
        woman.Activity = man.Activity = Activity.Reproduce;
        w.Run(new LawComplianceSystem());
        Assert.Equal(Activity.Socialise, woman.Activity);
        Assert.Equal(Activity.Socialise, man.Activity);
    }

    [Fact]
    public void LimitOfChildren_CountsOnlyTheCouplesSharedChildren()
    {
        var w = World(AlwaysObey, LawId.LimitOfChildren);
        var (woman, man) = w.AddCouple(w.AddHouse().Id);
        woman.ChildrenCount = w.Config.Laws.ChildLimit + 3; // from an earlier partner
        woman.ChildrenWithPartner = 0;
        woman.Activity = man.Activity = Activity.Reproduce;
        w.Run(new LawComplianceSystem());
        Assert.Equal(Activity.Reproduce, woman.Activity);
        Assert.Empty(w.EventsOf<LawBroken>());
    }

    [Fact]
    public void LimitOfChildren_BelowLimit_NotRelevant()
    {
        var w = World(AlwaysObey, LawId.LimitOfChildren);
        var (woman, man) = w.AddCouple(w.AddHouse().Id);
        woman.Activity = man.Activity = Activity.Reproduce;
        w.Run(new LawComplianceSystem());
        Assert.Equal(Activity.Reproduce, woman.Activity);
    }

    [Fact]
    public void RestDay_DecisionHoldsForTheWholeDay()
    {
        var w = World(AlwaysBreak, LawId.RestDay);
        w.SetTime(w.Config.Laws.RestDayOfWeek, 9);
        var v = w.AddVillager(setup: x => x.Activity = Activity.GatherFood);
        w.Run(new LawComplianceSystem());
        w.State.Tick++;
        v.Activity = Activity.GatherFood;
        w.Run(new LawComplianceSystem());
        Assert.Single(w.EventsOf<LawBroken>());
        Assert.Equal(Activity.GatherFood, v.Activity);
    }

    [Fact]
    public void RestDay_ObeyedOnce_KeepsResting()
    {
        var w = World(AlwaysObey, LawId.RestDay);
        w.SetTime(w.Config.Laws.RestDayOfWeek, 9);
        var v = w.AddVillager(setup: x => x.Activity = Activity.Build);
        w.Run(new LawComplianceSystem());
        Assert.Equal(Activity.Socialise, v.Activity);
        w.State.Tick++;
        v.Activity = Activity.Build;
        w.Run(new LawComplianceSystem());
        Assert.Equal(Activity.Socialise, v.Activity);
    }

    /// <summary>
    /// The same law, the same villagers, the same opportunity: with four laws in force, *that* law is broken more
    /// often than when it stands alone (not only because more laws mean more opportunities).
    /// </summary>
    [Fact]
    public void SameLaw_IsBrokenMoreOften_WhenMoreLawsAreActive()
    {
        int WorshipBreaks(params LawId[] laws)
        {
            var total = 0;
            for (var seed = 1; seed <= 20; seed++)
            {
                var w = new TestWorld(random: new Spg.Core.Randomness.SeededRandom(seed));
                w.State.ActiveLaws.AddRange(laws);
                var restDay = w.Config.Laws.RestDayOfWeek;
                w.SetTime((restDay + 1) % w.Config.Time.DaysPerWeek, w.Config.Laws.WorshipHour);
                // 4 per house: no crowding, so break chances stay well below the cap and the law count can show.
                var houses = Enumerable.Range(0, 25).Select(_ => w.AddHouse().Id).ToList();
                for (var i = 0; i < 100; i++)
                {
                    w.AddVillager(homeId: houses[i / 4], setup: x => x.Activity = Activity.Socialise);
                }

                w.Run(new LawComplianceSystem());
                total += w.EventsOf<LawBroken>().Count(e => e.Law == LawId.Worship);
            }

            return total;
        }

        var alone = WorshipBreaks(LawId.Worship);
        var withOthers = WorshipBreaks(LawId.Worship, LawId.NoStealing, LawId.RestDay, LawId.LimitOfChildren);
        Assert.True(withOthers > alone * 1.1, $"alone {alone}, with three other laws {withOthers}");
    }

    [Fact]
    public void MoreActiveLaws_MoreLawBroken_OnAverage()
    {
        long Count(params LawId[] laws)
        {
            long total = 0;
            foreach (var seed in new[] { 1L, 2, 3, 4, 5 })
            {
                var sim = new Simulation(TestConfig.Default, seed);
                foreach (var law in laws)
                {
                    sim.Enqueue(new Spg.Core.Commands.SetLawCommand(law, true));
                }

                sim.Events.Subscribe<LawBroken>(_ => total++);
                sim.Run(sim.Clock.TicksPerYear * 25);
            }

            return total;
        }

        var one = Count(LawId.Worship);
        var all = Count(LawId.Worship, LawId.NoStealing, LawId.RestDay, LawId.LimitOfChildren);
        Assert.True(all > one, $"one law: {one}, all laws: {all}");
        Assert.True(one > 0);
    }
}
