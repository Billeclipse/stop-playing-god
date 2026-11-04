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
    public void Scarcity_MakesMorePeopleWork()
    {
        int Workers(double food)
        {
            var w = new TestWorld(food: food);
            w.SetTime(0, 12);
            var home = w.AddHouse().Id;
            var people = Enumerable.Range(0, 30)
                .Select(_ => w.AddVillager(homeId: home, setup: x => { x.Needs.Energy = 90; x.Needs.Happiness = 10; x.Needs.Hunger = 0; }))
                .ToList();
            w.Run(new DecisionSystem());
            return people.Count(v => v.Activity is Activity.GatherFood or Activity.Build);
        }

        var plenty = Workers(100_000);
        var none = Workers(0);
        Assert.Equal(30, none);
        Assert.True(plenty < none, $"{plenty} worked with plenty of food");
    }

    [Fact]
    public void TheFirstTwo_AlwaysHaveABuilder_WhenHousingIsNeeded()
    {
        var w = new TestWorld(food: 1000);
        w.SetTime(0, 12);
        var home = w.AddHouse().Id;
        var (a, b) = w.AddCouple(home);
        for (var i = 0; i < 6; i++)
        {
            w.AddVillager(ageYears: 2, homeId: home);
        }

        foreach (var v in new[] { a, b })
        {
            v.Needs.Energy = 100;
            v.Needs.Happiness = 100;
            v.Needs.Hunger = 0;
        }

        w.Run(new DecisionSystem());
        Assert.Contains(Activity.Build, new[] { a.Activity, b.Activity });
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
    public void HungryPartner_IsNotPulledAwayFromAMeal()
    {
        var w = new TestWorld(food: 1000);
        w.SetTime(0, w.Config.Decision.ReproduceHour);
        var (woman, man) = w.AddCouple(w.AddHouse().Id);
        man.Needs.Hunger = 75;
        w.Run(new DecisionSystem());
        Assert.True(man.Activity is Activity.Eat or Activity.StealFood, $"partner did {man.Activity}");
        Assert.NotEqual(Activity.Reproduce, woman.Activity);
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
