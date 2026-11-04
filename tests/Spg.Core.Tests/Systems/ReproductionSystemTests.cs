using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class ReproductionSystemTests
{
    [Fact]
    public void Couple_TryingWithCertainChance_HasAChild()
    {
        var w = new TestWorld(random: new FixedRandom(0));
        var home = w.AddHouse().Id;
        var (woman, man) = w.AddCouple(home);
        woman.Activity = man.Activity = Activity.Reproduce;
        w.Run(new ReproductionSystem());

        Assert.Equal(3, w.State.Villagers.Count);
        var child = w.State.Villagers[2];
        Assert.Equal(woman.Id, child.MotherId);
        Assert.Equal(man.Id, child.FatherId);
        Assert.Equal(home, child.HomeId);
        Assert.Equal(LifeStage.Child, child.Stage);
        Assert.Equal(1, woman.ChildrenCount);
        Assert.True(woman.FertileAfterHour > w.Ctx.Hour);
        Assert.Single(w.EventsOf<VillagerBorn>());
    }

    [Fact]
    public void AfterABirth_TheMotherRestsForTheConfiguredYears()
    {
        var w = new TestWorld(random: new FixedRandom(0));
        var (woman, man) = w.AddCouple(w.AddHouse().Id);
        woman.Activity = man.Activity = Activity.Reproduce;
        w.Run(new ReproductionSystem());

        var rest = woman.FertileAfterHour - w.Ctx.Hour;
        Assert.Equal(w.Ctx.Clock.YearsToHours(w.Config.Reproduction.CooldownYears), rest);
        Assert.True(rest > w.Ctx.Clock.YearsToHours(1), "a mother should rest more than a year between children");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Couples_HoldOffOnChildren_WhileTheirHouseIsTooCrowded(bool crowded)
    {
        var w = new TestWorld(food: 10_000);
        var home = w.AddHouse();
        var (woman, _) = w.AddCouple(home.Id);
        var limit = (int)Math.Ceiling(home.Capacity * w.Config.Reproduction.MaxHomeCrowding);
        var children = crowded ? limit - 2 : limit - 3;
        for (var i = 0; i < children; i++)
        {
            w.AddVillager(ageYears: 2, homeId: home.Id, setup: x => x.MotherId = woman.Id);
        }

        w.Ctx.BeginTick();
        Assert.Equal(!crowded, Spg.Core.World.FamilyRules.CanTryForChild(w.Ctx, woman));
    }

    [Fact]
    public void PartnerNotTrying_NoChild()
    {
        var w = new TestWorld(random: new FixedRandom(0));
        var (woman, man) = w.AddCouple(w.AddHouse().Id);
        woman.Activity = Activity.Reproduce;
        man.Activity = Activity.Sleep;
        w.Run(new ReproductionSystem());
        Assert.Equal(2, w.State.Villagers.Count);
    }

    [Fact]
    public void PopulationCap_StopsBirths()
    {
        var config = TestConfig.Default with { Reproduction = TestConfig.Default.Reproduction with { PopulationCap = 2 } };
        var w = new TestWorld(config, new FixedRandom(0));
        var (woman, man) = w.AddCouple(w.AddHouse().Id);
        woman.Activity = man.Activity = Activity.Reproduce;
        w.Run(new ReproductionSystem());
        Assert.Equal(2, w.State.Villagers.Count);
    }

    [Fact]
    public void ChildTraits_StayInRange()
    {
        var w = new TestWorld(random: new FixedRandom(0));
        var (woman, man) = w.AddCouple(w.AddHouse().Id);
        woman.Traits.Obedience = 1;
        man.Traits.Obedience = 1;
        woman.Activity = man.Activity = Activity.Reproduce;
        w.Run(new ReproductionSystem());
        var t = w.State.Villagers[2].Traits;
        Assert.InRange(t.Obedience, 0, 1);
        Assert.InRange(t.Greed, 0, 1);
    }
}
