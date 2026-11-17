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
    public void BurnedPlot_IsRebuilt_BeforeNewPlotsFurtherOut()
    {
        var w = new TestWorld();
        var plots = w.Ctx.Layout.HousePlots;
        for (var i = 0; i < 4; i++)
        {
            w.State.Houses.Add(new House { Id = w.State.NextHouseId++, Tile = plots[i], Capacity = 5 });
        }

        w.State.Houses.RemoveAt(1); // plot 1 burned down
        w.AddVillager(setup: x => x.Activity = Activity.Build);
        w.Run(new ActivitySystem());
        Assert.Equal(plots[1], w.State.Construction!.Tile);
    }

    [Fact]
    public void FullValley_HasNoFreePlot_AndNobodyBuilds()
    {
        bool AnyoneBuilds(bool valleyFull)
        {
            var w = new TestWorld(food: 100_000);
            var plots = w.Ctx.Layout.HousePlots;
            foreach (var plot in valleyFull ? plots : plots.Take(1))
            {
                w.State.Houses.Add(new House { Id = w.State.NextHouseId++, Tile = plot, Capacity = 5 });
            }

            // Homeless villagers always demand housing; only a free plot decides whether anyone builds.
            w.SetTime(0, 12);
            var people = Enumerable.Range(0, 20)
                .Select(_ => w.AddVillager(setup: x => { x.Needs.Energy = 100; x.Needs.Hunger = 0; x.Needs.Happiness = 100; }))
                .ToList();
            w.Run(new DecisionSystem());
            return people.Exists(v => v.Activity == Activity.Build);
        }

        Assert.True(AnyoneBuilds(valleyFull: false));
        Assert.False(AnyoneBuilds(valleyFull: true));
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
