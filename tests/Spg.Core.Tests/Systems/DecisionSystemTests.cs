using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class DecisionSystemTests
{
    [Fact]
    public void HungryVillager_WithFood_Eats()
    {
        var w = new TestWorld(food: 50);
        w.SetTime(0, 12);
        var v = w.AddVillager(homeId: w.AddHouse().Id, setup: x => x.Needs.Hunger = 95);
        w.Run(new DecisionSystem());
        Assert.Equal(Activity.Eat, v.Activity);
    }

    [Fact]
    public void HungryVillager_WithoutFood_DoesSomethingElse()
    {
        var w = new TestWorld(food: 0);
        w.SetTime(0, 12);
        var v = w.AddVillager(homeId: w.AddHouse().Id, setup: x => x.Needs.Hunger = 95);
        w.Run(new DecisionSystem());
        Assert.NotEqual(Activity.Eat, v.Activity);
    }

    [Fact]
    public void TiredVillager_AtNight_Sleeps()
    {
        var w = new TestWorld();
        w.SetTime(0, 23);
        var v = w.AddVillager(homeId: w.AddHouse().Id, setup: x => x.Needs.Energy = 20);
        w.Run(new DecisionSystem());
        Assert.Equal(Activity.Sleep, v.Activity);
    }

    [Fact]
    public void RestedAdult_AtNoon_Works()
    {
        var w = new TestWorld();
        w.SetTime(0, 12);
        var v = w.AddVillager(homeId: w.AddHouse().Id, setup: x => { x.Needs.Energy = 100; x.Needs.Happiness = 100; x.Needs.Hunger = 0; });
        w.Run(new DecisionSystem());
        Assert.True(v.Activity is Activity.GatherFood or Activity.Build);
    }

    [Fact]
    public void YoungChild_NeverWorks()
    {
        var w = new TestWorld();
        w.SetTime(0, 12);
        var v = w.AddVillager(ageYears: 3, homeId: w.AddHouse().Id, setup: x => { x.Needs.Energy = 100; x.Needs.Happiness = 100; x.Needs.Hunger = 0; });
        w.Run(new DecisionSystem());
        Assert.Equal(Activity.Socialise, v.Activity);
    }

    [Fact]
    public void EligibleCouple_TriesForChild_AtReproduceHour()
    {
        var w = new TestWorld(food: 1000);
        w.SetTime(0, w.Config.Decision.ReproduceHour);
        var (woman, man) = w.AddCouple(w.AddHouse().Id);
        w.Run(new DecisionSystem());
        Assert.Equal(Activity.Reproduce, woman.Activity);
        Assert.Equal(Activity.Reproduce, man.Activity);
    }

    [Fact]
    public void Couple_WithoutFood_DoesNotTry()
    {
        var w = new TestWorld(food: 0);
        w.SetTime(0, w.Config.Decision.ReproduceHour);
        var (woman, _) = w.AddCouple(w.AddHouse().Id);
        w.Run(new DecisionSystem());
        Assert.NotEqual(Activity.Reproduce, woman.Activity);
    }
}
