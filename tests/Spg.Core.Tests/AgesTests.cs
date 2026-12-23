using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Model;
using Spg.Core.Tests.Support;
using Spg.Core.World;

namespace Spg.Core.Tests;

/// <summary>Nobody under 18 is an adult, has a partner or a child, or carries a grown-up's role (D133).</summary>
public sealed class AgesTests
{
    private const double ComingOfAge = 18;

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5.5, 9)]
    [InlineData(11, 18)]
    [InlineData(12, 19)]
    [InlineData(61, 68)]
    public void ChildhoodRunsFasterThanTheCalendar_AfterIt_AYearIsAYear(double calendarYears, double age)
    {
        var w = new TestWorld();
        var v = w.AddVillager(setup: x => x.AgeHours = w.Ctx.Clock.YearsToHours(calendarYears));
        Assert.Equal(age, w.Ctx.YearsOld(v), 9);
    }

    [Theory]
    [InlineData(1000, false)]
    [InlineData(1001, true)]
    [InlineData(1002, false)]
    [InlineData(1003, true)]
    [InlineData(1004, false)]
    [InlineData(1005, true)]
    public void NobodyUnder18_IsAGrownUp_In60Years(long seed, bool laws)
    {
        var sim = new Simulation(TestConfig.Default, seed);
        if (laws)
        {
            foreach (var law in sim.Config.Laws.Definitions)
            {
                sim.Enqueue(new SetLawCommand(law.Id, true));
            }
        }

        var partnered = 0;
        while (!sim.State.RunEnded && sim.State.Tick < sim.Clock.TicksPerYear * 60)
        {
            sim.Tick();
            var ctx = sim.Context;
            foreach (var v in sim.State.Villagers)
            {
                partnered += v.PartnerId is null ? 0 : 1;
                if (ctx.YearsOld(v) >= ComingOfAge)
                {
                    continue;
                }

                Assert.True(
                    v.Stage == LifeStage.Child && v.PartnerId is null && v.ChildrenCount == 0 && !Roles.IsRingleader(ctx, v)
                    && v.Id != sim.State.ProphetId && !sim.State.Demands.Any<Demand>(d => d is Trial or Ringleader or Prophecy && d.SubjectId == v.Id),
                    $"{v.FullName}, {ctx.YearsOld(v):0.0}, {v.Stage}, partner {v.PartnerId}, {v.ChildrenCount} children at tick {sim.State.Tick}");
            }
        }

        Assert.True(partnered > 0);
    }

    [Fact]
    public void AnAdultAgeUnder18_IsRefused()
    {
        var c = TestConfig.Default;
        Rejects(c with { Aging = c.Aging with { AdultAgeYears = 17.9 } }, "aging.adultAgeYears");
    }

    [Fact]
    public void ArrivingBeforeTheAdultAge_IsRefused()
    {
        var c = TestConfig.Default;
        Rejects(c with { Start = c.Start with { AgeYears = 17 } }, "start.ageYears");
        Rejects(c with { Immigration = c.Immigration with { MinAgeYears = 17 } }, "immigration ages"); // wanderers and strangers alike
    }

    private static void Rejects(GameConfig config, string setting) =>
        Assert.Contains(config.Validate(), e => e.Contains(setting, StringComparison.Ordinal));
}
