using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class NeedsSystemTests
{
    [Fact]
    public void AwakeVillager_GetsHungrierAndMoreTired()
    {
        var w = new TestWorld();
        var v = w.AddVillager(homeId: w.AddHouse().Id);
        w.Run(new NeedsSystem());
        Assert.True(v.Needs.Hunger > 20);
        Assert.True(v.Needs.Energy < 80);
    }

    [Fact]
    public void SleepingVillager_RegainsEnergy()
    {
        var w = new TestWorld();
        var v = w.AddVillager(homeId: w.AddHouse().Id, setup: x => x.Activity = Activity.Sleep);
        w.Run(new NeedsSystem());
        Assert.True(v.Needs.Energy > 80);
    }

    [Fact]
    public void Hunger_IsClampedAt100_AndStarvationAccumulates()
    {
        var w = new TestWorld();
        var v = w.AddVillager(homeId: w.AddHouse().Id, setup: x => x.Needs.Hunger = 99.9);
        w.Run(new NeedsSystem());
        w.Run(new NeedsSystem());
        Assert.Equal(100, v.Needs.Hunger);
        Assert.Equal(2 * w.Config.Time.HoursPerTick, v.StarvingHours);
    }

    [Fact]
    public void Homeless_StarvingVillager_BecomesUnhappy()
    {
        var w = new TestWorld();
        var v = w.AddVillager(setup: x => { x.Needs.Hunger = 100; x.Needs.Happiness = 60; });
        for (var i = 0; i < 10; i++)
        {
            w.Run(new NeedsSystem());
        }

        Assert.True(v.Needs.Happiness < 60);
    }
}
