using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;
using Spg.Core.World;

namespace Spg.Core.Tests;

public sealed class BuildersTests
{
    private static readonly Spg.Core.Config.WorkConfig Linear = TestConfig.Default.Work with { BuilderShare = 0.3, HouseCapacity = 5, BuilderGrowthExponent = 1 };
    private static readonly Spg.Core.Config.WorkConfig SquareRoot = Linear with { BuilderGrowthExponent = 0.5 };

    [Theory]
    [InlineData(10, 0, 0)]   // nobody needs a home
    [InlineData(10, 1, 1)]   // one missing place: one builder
    [InlineData(10, 4, 1)]
    [InlineData(10, 5, 2)]   // a whole house missing: one more
    [InlineData(10, 12, 3)]
    [InlineData(10, 40, 3)]  // capped by the share of workers: ceil(0.3 × 10)
    [InlineData(100, 40, 9)] // a big town with a big shortage calls many hands
    [InlineData(2, 9, 1)]    // the First Two: at least one builder
    [InlineData(0, 9, 0)]
    public void Count_GrowsWithTheShortage_UpToTheBuilderShare(int workers, int shortage, int expected)
    {
        Assert.Equal(expected, Builders.Count(Linear, workers, shortage));
    }

    [Theory]
    [InlineData(100, 4, 1)]   // under one missing house
    [InlineData(100, 5, 2)]   // 1 house: 1 + 1
    [InlineData(100, 20, 3)]  // 4 houses: 1 + 2
    [InlineData(100, 45, 4)]  // 9 houses: 1 + 3
    [InlineData(100, 500, 11)] // 100 houses: 1 + 10
    [InlineData(10, 500, 3)]  // still capped by the share of workers
    public void WithAnExponentBelowOne_BuildersGrowSlowerThanTheShortage(int workers, int shortage, int expected)
    {
        Assert.Equal(expected, Builders.Count(SquareRoot, workers, shortage));
    }

    [Fact]
    public void ABigShortage_PutsSeveralVillagersOnTheSite()
    {
        var w = new TestWorld(food: 10_000);
        w.SetTime(0, 12);
        var home = w.AddHouse().Id;
        for (var i = 0; i < 20; i++)
        {
            w.AddVillager(ageYears: 30, homeId: home, setup: x =>
            {
                x.MotherId = 900 + i;
                x.Needs.Energy = 100;
                x.Needs.Happiness = 100;
                x.Needs.Hunger = 0;
            });
        }

        w.State.HousingShortage = 15;
        w.Run(new DecisionSystem());

        var expected = Builders.Count(w.Config.Work, 20, 15);
        Assert.True(expected > 1);
        Assert.Equal(expected, w.State.Villagers.Count(v => v.Activity == Activity.Build));
    }
}
