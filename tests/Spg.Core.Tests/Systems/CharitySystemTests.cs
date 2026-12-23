using Spg.Core.Commands;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>Charity (design-v0.3 §B5 #7): who shares a meal with whom, and that it does not do away with theft.</summary>
public sealed class CharitySystemTests
{
    private readonly TestWorld _w = new();
    private readonly Villager _giver;
    private readonly Villager _friend;

    public CharitySystemTests()
    {
        _giver = _w.AddVillager(setup: v => (v.Traits.Faith, v.Traits.Greed, v.Activity) = (0.7, 0.3, Activity.GatherFood));
        _friend = _w.AddVillager(setup: v => (v.Needs.Hunger, v.Activity) = (80, Activity.StealFood));
        _giver.Ties.Add(new Tie(_friend.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
        _friend.Ties.Add(new Tie(_giver.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
    }

    private MealGiven[] Meals()
    {
        _w.Run(new CharitySystem());
        return _w.EventsOf<MealGiven>().ToArray();
    }

    [Fact]
    public void AHungryFriendOnTheWayToSteal_IsFedFromTheStores_AndDoesNotSteal()
    {
        Assert.Equal([new MealGiven(0, _giver.Id, _friend.Id, PreventedTheft: true)], Meals());
        Assert.Equal(100 - _w.Config.Work.FoodPerMeal, _w.State.Food, 9);
        Assert.Equal(80 - _w.Config.Work.HungerReliefPerMeal, _friend.Needs.Hunger, 9);
        Assert.Equal(Activity.Idle, _friend.Activity);

        // One meal a day.
        _friend.Needs.Hunger = 80;
        _w.State.Tick += 5;
        Assert.Single(Meals());
        _w.State.Tick += _w.Ctx.Clock.TicksPerDay;
        Assert.Equal(2, Meals().Length);
    }

    [Theory]
    [InlineData("doubter")]
    [InlineData("greedy")]
    [InlineData("hungry giver")]
    [InlineData("sleeping giver")]
    [InlineData("child")]
    [InlineData("fed friend")]
    [InlineData("friend at table")]
    [InlineData("stranger")]
    [InlineData("empty stores")]
    public void WithoutFaithGenerosityOrNeed_NothingIsShared(string why)
    {
        switch (why)
        {
            case "doubter": _giver.Traits.Faith = 0.69; break;
            case "greedy": _giver.Traits.Greed = 0.31; break;
            case "hungry giver": _giver.Needs.Hunger = 50; break;
            case "sleeping giver": _giver.Activity = Activity.Sleep; break;
            case "child": _giver.Stage = LifeStage.Child; break;
            case "fed friend": _friend.Needs.Hunger = 49; break;
            case "friend at table": _friend.Activity = Activity.Eat; break;
            case "stranger": _giver.Ties.Clear(); break;
            case "empty stores": _w.State.Food = 0.5; break;
        }

        Assert.Empty(Meals());
    }

    [Fact]
    public void AFriendComesBeforeAHousemate_AndAHousemateIsFedToo()
    {
        var home = _w.AddHouse().Id;
        _giver.HomeId = home;
        var housemate = _w.AddVillager(homeId: home, setup: v => (v.Needs.Hunger, v.Activity) = (95, Activity.GatherFood));
        Assert.Equal(_friend.Id, Assert.Single(Meals()).ReceiverId);
        _w.State.Tick += _w.Ctx.Clock.TicksPerDay;
        Assert.Equal(new MealGiven(_w.State.Tick, _giver.Id, housemate.Id, PreventedTheft: false), Meals()[1]);
        Assert.Equal(Activity.GatherFood, housemate.Activity);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OverManyTowns_CharityPreventsSomeThefts_ButFewerThanTheCap(bool laws)
    {
        var (prevented, thefts) = (0, 0);
        Parallel.For(0, 8, i =>
        {
            var sim = new Simulation(TestConfig.Default, 500 + i);
            foreach (var law in laws ? sim.Config.Laws.Definitions : [])
            {
                sim.Enqueue(new SetLawCommand(law.Id, true));
            }

            var mine = 0;
            sim.Events.Subscribe<MealGiven>(e => mine += e.PreventedTheft ? 1 : 0);
            var stolen = 0;
            while (sim.State.Tick < sim.Clock.TicksPerYear * 45)
            {
                sim.Tick();
                stolen += sim.State.Villagers.Count(v => v.Activity == Activity.StealFood);
            }

            Interlocked.Add(ref prevented, mine);
            Interlocked.Add(ref thefts, stolen);
        });
        Assert.InRange(prevented / (double)(prevented + thefts), 0.0001, TestConfig.Default.Targets.CharityMaxTheftsPrevented);
    }
}
