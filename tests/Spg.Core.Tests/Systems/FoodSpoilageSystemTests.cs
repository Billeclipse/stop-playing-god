using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class FoodSpoilageSystemTests
{
    [Fact]
    public void Food_Rots_OncePerDay()
    {
        var w = new TestWorld(food: 100);
        w.SetTime(1, 0);
        w.Run(new FoodSpoilageSystem());
        Assert.Equal(100 * (1 - w.Config.Work.FoodSpoilagePerDay), w.State.Food, 6);
        w.SetTime(1, 5);
        w.Run(new FoodSpoilageSystem());
        Assert.Equal(100 * (1 - w.Config.Work.FoodSpoilagePerDay), w.State.Food, 6);
    }
}
