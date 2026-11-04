using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class DivinePowerSystemTests
{
    [Fact]
    public void Power_RegeneratesFaster_WithMoreFaith()
    {
        var faithful = new TestWorld();
        faithful.AddVillager(setup: v => v.Traits.Faith = 1);
        var faithless = new TestWorld();
        faithless.AddVillager(setup: v => v.Traits.Faith = 0);
        faithful.Run(new DivinePowerSystem());
        faithless.Run(new DivinePowerSystem());
        Assert.True(faithful.State.DivinePower > faithless.State.DivinePower);
        Assert.True(faithless.State.DivinePower > 0);
    }

    [Fact]
    public void Power_IsCapped()
    {
        var w = new TestWorld();
        w.State.DivinePower = w.Config.DivinePower.Max;
        w.AddVillager(setup: v => v.Traits.Faith = 1);
        w.Run(new DivinePowerSystem());
        Assert.Equal(w.Config.DivinePower.Max, w.State.DivinePower);
    }
}
