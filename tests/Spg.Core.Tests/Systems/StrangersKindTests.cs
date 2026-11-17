using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Demands;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>Strangers at the gate (design-v0.2 §2.3 #3): when they come, what each answer does, how Conscience sees it.</summary>
public sealed class StrangersKindTests
{
    private static GameConfig OnlyStrangers()
    {
        var d = TestConfig.Default.Demands;
        return TestConfig.Default with
        {
            Demands = d with { FirstAfterYears = 0, MinPopulation = 0, Prayer = d.Prayer with { Weight = 0 }, Trial = d.Trial with { Weight = 0 } },
        };
    }

    /// <summary>A town of <paramref name="people"/> with <paramref name="foodPerHead"/> food each and <paramref name="freePlots"/> plots left.</summary>
    private static TestWorld Town(int people = 20, double foodPerHead = 5, int? freePlots = null, double greed = 0.5)
    {
        var w = new TestWorld(OnlyStrangers(), new FixedRandom(0));
        for (var i = 0; i < people; i++)
        {
            w.AddVillager(setup: v => v.Traits.Greed = greed);
        }

        w.State.Food = foodPerHead * people;
        if (freePlots is { } free)
        {
            foreach (var plot in w.Ctx.Layout.HousePlots.Skip(free))
            {
                w.State.Houses.Add(new House { Id = w.State.NextHouseId++, Capacity = 5, Tile = plot });
            }
        }

        return w;
    }

    private static Strangers Raise(TestWorld w)
    {
        w.Run(new DemandSystem());
        return Assert.Single(w.State.Demands.All<Strangers>());
    }

    private static DemandAnswered Answer(TestWorld w, Strangers s, string option)
    {
        Assert.True(new AnswerDemandCommand(s.Id, option).Apply(w.Ctx));
        return w.EventsOf<DemandAnswered>().Last();
    }

    [Fact]
    public void StrangersCome_ToATownBigEnough_AtMostOncePerCooldown()
    {
        var small = Town(people: 5);
        small.Run(new DemandSystem());
        Assert.Empty(small.State.Demands.Open);

        var w = Town();
        var s = Raise(w);
        var cfg = w.Config.Demands.Strangers;
        Assert.InRange(s.Count, cfg.MinCount, cfg.MaxCount);
        Assert.Null(s.SubjectId);
        Assert.Contains(s.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), s.Title, StringComparison.Ordinal);
        Assert.Equal(Strangers.TownOption, s.Default.Id);

        Answer(w, s, Strangers.TurnAwayOption);
        w.State.Tick += 10;
        w.State.NextDemandTick = w.State.Tick;
        w.Run(new DemandSystem());
        Assert.Empty(w.State.Demands.Open);
    }

    [Theory]
    [InlineData(5, 4, DemandJudgment.Right)]     // room: plots and food
    [InlineData(5, 0, DemandJudgment.Wrong)]     // no plot left
    [InlineData(1, 4, DemandJudgment.Neutral)]   // plots but little food
    public void Welcome_SettlesThemAll_JudgedByTheRoomLeft(double foodPerHead, int freePlots, DemandJudgment expected)
    {
        var w = Town(foodPerHead: foodPerHead, freePlots: freePlots);
        var s = Raise(w);
        var before = w.State.Population;
        Assert.Equal(expected, Answer(w, s, Strangers.WelcomeOption).Judgment);
        Assert.Equal(before + s.Count, w.State.Population);
        Assert.Equal(s.Count, w.EventsOf<VillagerArrived>().Count());
        Assert.All(w.State.Villagers.Skip(before), v => Assert.Equal(LifeStage.Adult, v.Stage));
    }

    [Theory]
    [InlineData(5, 4, DemandJudgment.Wrong)]     // a closed door on an open valley
    [InlineData(5, 0, DemandJudgment.Neutral)]
    public void TurnAway_IsJudgedByTheRoomLeft_AndTheyMayComeBackAsRaiders(double foodPerHead, int freePlots, DemandJudgment expected)
    {
        var w = Town(foodPerHead: foodPerHead, freePlots: freePlots);
        var before = w.State.Population;
        Assert.Equal(expected, Answer(w, Raise(w), Strangers.TurnAwayOption).Judgment);
        Assert.Equal(before, w.State.Population);

        var raid = Assert.Single(w.State.Echoes);
        Assert.Equal(ScheduledEcho.Raid, raid.Kind);
        var food = w.State.Food;
        w.State.Tick = raid.Tick;
        w.Run(new EchoSystem());
        Assert.True(w.State.Food < food * (1 - w.Config.Demands.Strangers.RaidFoodLoss) + 1e-6);
        Assert.Single(w.EventsOf<EchoFired>());
        Assert.Single(w.EventsOf<RiotBroke>()); // FixedRandom(0): the riot roll succeeds
    }

    [Theory]
    [InlineData(0.3, true)]
    [InlineData(0.8, false)]
    public void Silence_TheTownDecides_HalfComeInToAGenerousTown_NoneToAGreedyOne(double greed, bool someSettle)
    {
        var w = Town(greed: greed);
        var s = Raise(w);
        var before = w.State.Population;
        w.State.Tick = s.ExpiresTick;
        w.Run(new DemandSystem());
        var timedOut = Assert.Single(w.EventsOf<DemandTimedOut>());
        Assert.Equal((Strangers.TownOption, DemandJudgment.Neutral), (timedOut.OptionId, timedOut.Judgment));
        Assert.Equal(someSettle ? before + (s.Count / 2) : before, w.State.Population);
    }

    [Fact]
    public void TheDeciding_TownFacts_AreFreePlotsAndFoodAHead()
    {
        var w = Town(people: 10, foodPerHead: 3.5, freePlots: 3);
        Assert.Equal(3, DemandFacts.FreePlots(w.Ctx));
        Assert.Equal(3.5, DemandFacts.FoodPerHead(w.State), 6);
    }
}
