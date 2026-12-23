using Spg.Core.Board;
using Spg.Core.Commands;
using Spg.Core.Demands;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Board;

public sealed class VillagerBoardTests
{
    private static TestWorld Town()
    {
        var w = new TestWorld();
        w.SetTime(10, 12);
        return w;
    }

    private static long HoursAgo(TestWorld w, double hours) => w.State.Tick - (long)(hours / w.Config.Time.HoursPerTick);

    [Fact]
    public void DefaultOrder_IsMostLawsBroken_ThenMostRecent_ThenId()
    {
        var w = Town();
        var never = w.AddVillager();
        var twiceLongAgo = w.AddVillager(setup: x => { x.LawsBroken = 2; x.LastLawBrokenTick = HoursAgo(w, 60); });
        var twiceJustNow = w.AddVillager(setup: x => { x.LawsBroken = 2; x.LastLawBrokenTick = HoursAgo(w, 1); });
        var fiveTimes = w.AddVillager(setup: x => { x.LawsBroken = 5; x.LastLawBrokenTick = HoursAgo(w, 100); });
        var alsoNever = w.AddVillager();

        var ids = VillagerBoard.Rows(w.Ctx).Select(r => r.Id).ToList();

        Assert.Equal(new[] { fiveTimes.Id, twiceJustNow.Id, twiceLongAgo.Id, never.Id, alsoNever.Id }, ids);
    }

    [Fact]
    public void LeastHappy_PutsTheUnhappiestFirst()
    {
        var w = Town();
        var content = w.AddVillager(setup: x => x.Needs.Happiness = 80);
        var miserable = w.AddVillager(setup: x => x.Needs.Happiness = 5);
        var middling = w.AddVillager(setup: x => x.Needs.Happiness = 50);

        var ids = VillagerBoard.Rows(w.Ctx, VillagerSort.LeastHappy).Select(r => r.Id).ToList();

        Assert.Equal(new[] { miserable.Id, middling.Id, content.Id }, ids);
    }

    [Fact]
    public void Oldest_PutsTheEldestFirst()
    {
        var w = Town();
        var child = w.AddVillager(ageYears: 3);
        var elder = w.AddVillager(ageYears: 55);
        var adult = w.AddVillager(ageYears: 25);

        var rows = VillagerBoard.Rows(w.Ctx, VillagerSort.Oldest);

        Assert.Equal(new[] { elder.Id, adult.Id, child.Id }, rows.Select(r => r.Id));
        Assert.Equal(55, rows[0].AgeYears, 1);
        Assert.Equal(LifeStage.Elder, rows[0].Stage);
    }

    [Fact]
    public void Rows_CarryWhatTheBoardShows()
    {
        var w = Town();
        var home = w.AddHouse();
        var v = w.AddVillager(homeId: home.Id, setup: x =>
        {
            x.Needs.Happiness = 42;
            x.LawsBroken = 3;
            x.LawsBrokenKinds.AddRange([NoStealingLaw.Key, RestDayLaw.Key]);
            x.LastLawBrokenTick = HoursAgo(w, 2);
            x.RecentBreakTicks.Add(HoursAgo(w, 2));
        });

        var row = Assert.Single(VillagerBoard.Rows(w.Ctx));

        Assert.Equal(v.Id, row.Id);
        Assert.Equal(v.FullName, row.FullName);
        Assert.Equal(42, row.Happiness);
        Assert.Equal(3, row.LawsBroken);
        Assert.Equal(new[] { NoStealingLaw.Key, RestDayLaw.Key }, row.LawKinds);
        Assert.True(row.BrokeRecently);
        Assert.Equal(home.Id, row.HomeId);
    }

    [Theory]
    [InlineData(0.01, true)]
    [InlineData(0.5, true)]
    [InlineData(0.99, true)]
    [InlineData(1, false)]
    [InlineData(1.5, false)]
    public void TheRedDot_ASmite_AndTheInspector_CountTheSameYear(double yearsAgo, bool expected)
    {
        var w = Town();
        w.State.DivinePower = 100;
        w.State.Tick = w.Ctx.Clock.TicksPerYear * 3;
        var v = w.AddVillager();
        var now = w.State.Tick;
        w.State.Tick -= (long)Math.Round(yearsAgo * w.Ctx.Clock.TicksPerYear);
        LawComplianceSystem.RecordBreak(w.Ctx, v, NoStealingLaw.Key);
        w.State.Tick = now;
        w.AddVillager();

        var row = VillagerBoard.Rows(w.Ctx).Single(r => r.Id == v.Id);
        Assert.Equal(expected, DemandFacts.BreaksThisYear(w.Ctx, v) > 0);
        new SmiteCommand(v.Id).Apply(w.Ctx);

        Assert.Equal(expected, row.BrokeRecently);
        Assert.Equal(expected, w.EventsOf<VillagerSmitten>().Single().BrokeLawRecently);
    }

    [Fact]
    public void Fill_ReusesTheGivenList()
    {
        var w = Town();
        w.AddVillager();
        w.AddVillager();
        var rows = new List<VillagerBoardRow> { default, default, default, default };

        VillagerBoard.Fill(rows, w.Ctx, VillagerSort.MostLawsBroken);

        Assert.Equal(2, rows.Count);
    }

    [Fact]
    public void Summary_CountsHappyOkAndUnhappy()
    {
        var w = Town();
        var p = w.Config.Presentation;
        w.AddVillager(setup: x => x.Needs.Happiness = p.BoardHappyAtLeast);
        w.AddVillager(setup: x => x.Needs.Happiness = 99);
        w.AddVillager(setup: x => x.Needs.Happiness = p.BoardUnhappyBelow);
        w.AddVillager(setup: x => x.Needs.Happiness = p.BoardUnhappyBelow - 0.1);

        var summary = VillagerBoard.Summary(w.State, p);

        Assert.Equal(new HappinessSummary(2, 1, 1), summary);
        Assert.Equal(4, summary.Total);
    }

    [Fact]
    public void TheBoard_ChangesNothing()
    {
        var sim = new Simulation(TestConfig.Default, 3);
        sim.Run(sim.Clock.TicksPerYear * 10);
        var before = Serialization.TownStateSerializer.Serialize(sim.State);

        VillagerBoard.Rows(sim.Context, VillagerSort.LeastHappy);
        VillagerBoard.Summary(sim.State, sim.Config.Presentation);

        Assert.Equal(before, Serialization.TownStateSerializer.Serialize(sim.State));
    }
}
