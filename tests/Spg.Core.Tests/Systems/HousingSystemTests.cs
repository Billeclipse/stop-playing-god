using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class HousingSystemTests
{
    private static Spg.Core.Config.GameConfig AlwaysPair() => TestConfig.Default with
    {
        Housing = TestConfig.Default.Housing with { PairingChancePerDay = 1 },
        Immigration = TestConfig.Default.Immigration with { DailyChance = 0 },
    };

    [Fact]
    public void Singles_Pair_AtStartOfDay()
    {
        var w = new TestWorld(AlwaysPair());
        var home = w.AddHouse().Id;
        var a = w.AddVillager(Sex.Female, homeId: home);
        var b = w.AddVillager(Sex.Male, homeId: home);
        w.SetTime(1, 0);
        w.Run(new HousingSystem());
        Assert.Equal(b.Id, a.PartnerId);
        Assert.Equal(a.Id, b.PartnerId);
        Assert.Single(w.EventsOf<CoupleFormed>());
    }

    [Fact]
    public void TheOnlyCompatibleMan_AmongManyBrothers_IsFound()
    {
        var w = new TestWorld(AlwaysPair());
        var home = w.AddHouse().Id;
        var woman = w.AddVillager(Sex.Female, homeId: home, setup: x => x.MotherId = 99);
        for (var i = 0; i < 30; i++)
        {
            w.AddVillager(Sex.Male, homeId: home, setup: x => x.MotherId = 99);
        }

        var stranger = w.AddVillager(Sex.Male, homeId: home, setup: x => x.MotherId = 77);
        w.SetTime(1, 0);
        w.Run(new HousingSystem());
        Assert.Equal(stranger.Id, woman.PartnerId);
    }

    [Fact]
    public void NewCouple_StartsCountingSharedChildrenFromZero()
    {
        var w = new TestWorld(AlwaysPair());
        var home = w.AddHouse().Id;
        var a = w.AddVillager(Sex.Female, homeId: home, setup: x => { x.ChildrenCount = 5; x.ChildrenWithPartner = 5; });
        var b = w.AddVillager(Sex.Male, homeId: home);
        w.SetTime(1, 0);
        w.Run(new HousingSystem());
        Assert.Equal(b.Id, a.PartnerId);
        Assert.Equal(0, a.ChildrenWithPartner);
        Assert.Equal(5, a.ChildrenCount);
    }

    [Fact]
    public void Siblings_DoNotPair()
    {
        var w = new TestWorld(AlwaysPair());
        var home = w.AddHouse().Id;
        var a = w.AddVillager(Sex.Female, homeId: home, setup: x => x.MotherId = 99);
        var b = w.AddVillager(Sex.Male, homeId: home, setup: x => x.MotherId = 99);
        w.SetTime(1, 0);
        w.Run(new HousingSystem());
        Assert.Null(a.PartnerId);
        Assert.Null(b.PartnerId);
    }

    [Fact]
    public void LonelySiblings_AttractAWanderer()
    {
        var config = AlwaysPair() with { Immigration = TestConfig.Default.Immigration with { DailyChance = 1 } };
        var w = new TestWorld(config);
        var home = w.AddHouse().Id;
        w.AddVillager(Sex.Female, homeId: home, setup: x => x.MotherId = 99);
        w.AddVillager(Sex.Male, homeId: home, setup: x => x.MotherId = 99);
        w.SetTime(1, 0);
        w.Run(new HousingSystem());
        Assert.Equal(3, w.State.Villagers.Count);
        Assert.Single(w.EventsOf<VillagerArrived>());
    }

    [Fact]
    public void NobodySettles_InALostTown()
    {
        // Otherwise the last lonely survivor keeps drawing newcomers and the town never ends.
        var config = AlwaysPair() with { Immigration = TestConfig.Default.Immigration with { DailyChance = 1 } };
        var w = new TestWorld(config);
        var home = w.AddHouse().Id;
        w.AddVillager(Sex.Female, homeId: home, setup: x => x.MotherId = 99);
        w.AddVillager(Sex.Male, homeId: home, setup: x => x.MotherId = 99);
        w.State.IsLost = true;
        w.SetTime(1, 0);
        w.Run(new HousingSystem());
        Assert.Equal(2, w.State.Villagers.Count);
        Assert.Empty(w.EventsOf<VillagerArrived>());
    }
}
