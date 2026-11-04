using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class ActivitySystemTests
{
    [Fact]
    public void Eating_ConsumesFood_AndRelievesHunger()
    {
        var w = new TestWorld(food: 10);
        var v = w.AddVillager(setup: x => { x.Needs.Hunger = 80; x.Activity = Activity.Eat; });
        w.Run(new ActivitySystem());
        Assert.Equal(10 - w.Config.Work.FoodPerMeal, w.State.Food, 6);
        Assert.True(v.Needs.Hunger < 80);
    }

    [Fact]
    public void Eating_WithEmptyStockpile_DoesNothing()
    {
        var w = new TestWorld(food: 0);
        var v = w.AddVillager(setup: x => { x.Needs.Hunger = 80; x.Activity = Activity.Eat; });
        w.Run(new ActivitySystem());
        Assert.Equal(0, w.State.Food);
        Assert.Equal(80, v.Needs.Hunger);
    }

    [Fact]
    public void Gathering_AddsFood()
    {
        var w = new TestWorld(food: 0);
        w.AddVillager(setup: x => x.Activity = Activity.GatherFood);
        w.Run(new ActivitySystem());
        var season = w.Ctx.Clock.Season(w.State.Tick, w.Config.Work.HarvestSeasonAmplitude);
        Assert.Equal(w.Config.Work.GatherPerHour * w.Config.Time.HoursPerTick * season, w.State.Food, 6);
    }

    [Fact]
    public void Harvest_IsBetterInSummerThanInWinter()
    {
        double Yield(int day)
        {
            var w = new TestWorld(food: 0);
            w.SetTime(day, 12);
            w.AddVillager(setup: x => x.Activity = Activity.GatherFood);
            w.Run(new ActivitySystem());
            return w.State.Food;
        }

        var days = TestConfig.Default.Time.DaysPerYear;
        Assert.True(Yield(days / 4) > Yield(3 * days / 4) * 1.5);
    }

    [Fact]
    public void Building_EventuallyFinishesAHouse()
    {
        var w = new TestWorld();
        w.AddHouse();
        w.AddVillager(setup: x => x.Activity = Activity.Build);
        var ticks = (int)Math.Ceiling(w.Config.Work.HouseCost / (w.Config.Work.BuildPerHour * w.Config.Time.HoursPerTick));
        for (var i = 0; i < ticks; i++)
        {
            w.Run(new ActivitySystem());
        }

        Assert.Equal(2, w.State.Houses.Count);
        Assert.Null(w.State.Construction);
        Assert.Single(w.EventsOf<HouseBuilt>());
    }

    [Fact]
    public void SwitchingActivity_MovesVillager()
    {
        var w = new TestWorld();
        var v = w.AddVillager(setup: x => { x.Tile = new TilePos(-5, -5); x.Activity = Activity.Socialise; x.PreviousActivity = Activity.Sleep; });
        w.Run(new ActivitySystem());
        Assert.NotEqual(new TilePos(-5, -5), v.Tile);
    }
}
