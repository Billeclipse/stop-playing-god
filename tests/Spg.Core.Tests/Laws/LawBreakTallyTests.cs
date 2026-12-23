using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Laws;

/// <summary>The side panel's "62 of 74 kept it this year" must be the truth: living people, each once, within a year.</summary>
public sealed class LawBreakTallyTests
{
    [Fact]
    public void CountsEachLivingBreakerOnce_ForOneYear_PerLaw()
    {
        var w = new TestWorld();
        var (a, b, c) = (w.AddVillager(), w.AddVillager(), w.AddVillager());
        var tally = new LawBreakTally(w.Ctx);
        Break(a.Id);
        Break(a.Id);
        Break(b.Id);
        w.Ctx.Publish(new LawBroken(w.State.Tick, c.Id, WorshipLaw.Key));
        Assert.Equal(2, tally.ThisYear(RestDayLaw.Key));
        Assert.Equal(1, tally.ThisYear(WorshipLaw.Key));
        Assert.Equal(0, tally.ThisYear(NoStealingLaw.Key));

        w.State.Villagers.Remove(b);
        Assert.Equal(1, tally.ThisYear(RestDayLaw.Key));

        w.State.Tick += w.Ctx.Clock.TicksPerYear;
        Assert.Equal(0, tally.ThisYear(RestDayLaw.Key));

        void Break(int id) => w.Ctx.Publish(new LawBroken(w.State.Tick, id, RestDayLaw.Key));
    }
}
