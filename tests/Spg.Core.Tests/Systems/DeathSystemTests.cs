using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class DeathSystemTests
{
    [Fact]
    public void Starving_TooLong_Dies_AndWidowIsSingle()
    {
        var w = new TestWorld(random: new FixedRandom(0.9999));
        var (woman, man) = w.AddCouple(w.AddHouse().Id);
        man.StarvingHours = w.Config.Death.StarvationHoursToDeath;
        w.Run(new DeathSystem());

        Assert.DoesNotContain(man, w.State.Villagers);
        Assert.Null(woman.PartnerId);
        var died = Assert.Single(w.EventsOf<VillagerDied>());
        Assert.Equal(DeathCause.Starvation, died.Cause);
        Assert.Equal(1, w.State.Stats.DeathsByCause[DeathCause.Starvation]);
    }

    [Fact]
    public void MaxAge_AlwaysDies()
    {
        var w = new TestWorld(random: new FixedRandom(0.9999));
        w.AddVillager(ageYears: w.Config.Death.MaxAgeYears + 1);
        w.SetTime(0, 5);
        w.Run(new DeathSystem());
        Assert.Empty(w.State.Villagers);
    }

    [Theory]
    [InlineData(0.99, true)]
    [InlineData(1.01, false)]
    public void Elders_DieAtTheConfiguredChancePerYear_RolledOnceADay(double rollFactor, bool dies)
    {
        var config = TestConfig.Default;
        var perDay = 1 - Math.Pow(1 - config.Death.OldAgeChancePerYear, 1.0 / config.Time.DaysPerYear);
        var w = new TestWorld(random: new FixedRandom(perDay * rollFactor));
        w.AddVillager(ageYears: config.Aging.ElderAgeYears);
        w.SetTime(1, 0);
        w.Run(new DeathSystem());
        Assert.Equal(dies, w.State.Villagers.Count == 0 || w.State.Villagers[0].PendingDeath is not null);
    }

    [Fact]
    public void HealthyAdult_Survives()
    {
        var w = new TestWorld(random: new FixedRandom(0));
        w.AddVillager(ageYears: 30);
        w.SetTime(1, 0);
        w.Run(new DeathSystem());
        Assert.Single(w.State.Villagers);
    }

    [Fact]
    public void PendingDeath_IsResolved_WithItsCause()
    {
        var w = new TestWorld();
        w.AddVillager(setup: v => v.PendingDeath = DeathCause.Smitten);
        w.Run(new DeathSystem());
        Assert.Equal(DeathCause.Smitten, Assert.Single(w.EventsOf<VillagerDied>()).Cause);
    }
}
