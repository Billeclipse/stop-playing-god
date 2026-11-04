using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class AgingSystemTests
{
    [Fact]
    public void Child_BecomesAdult_AtThreshold_AndEventFires()
    {
        var w = new TestWorld();
        var v = w.AddVillager(ageYears: 1);
        v.AgeHours = w.Ctx.Clock.YearsToHours(w.Config.Aging.AdultAgeYears) - 1;
        v.Stage = LifeStage.Child;
        w.Run(new AgingSystem());
        Assert.Equal(LifeStage.Adult, v.Stage);
        Assert.Single(w.EventsOf<LifeStageChanged>());
    }

    [Fact]
    public void Adult_StaysAdult_NoEvent()
    {
        var w = new TestWorld();
        var v = w.AddVillager(ageYears: 30);
        var before = v.AgeHours;
        w.Run(new AgingSystem());
        Assert.Equal(before + w.Config.Time.HoursPerTick, v.AgeHours);
        Assert.Empty(w.EventsOf<LifeStageChanged>());
    }
}
