using Spg.Core.Commands;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Commands;

/// <summary>Bless and Inspire aimed at one villager (design-v0.3 §B5): what they cost, whom they reach, how Restraint counts them.</summary>
public sealed class OneVillagerPowerTests
{
    private readonly TestWorld _w = new();
    private readonly Villager _target;
    private readonly Villager _housemate;
    private readonly Villager _neighbour;

    public OneVillagerPowerTests()
    {
        var home = _w.AddHouse().Id;
        _target = _w.AddVillager(homeId: home);
        _housemate = _w.AddVillager(homeId: home);
        _neighbour = _w.AddVillager(homeId: _w.AddHouse().Id);
        _w.State.DivinePower = 50;
    }

    [Fact]
    public void Blessing_GladdensTheWholeHouse_EndsTheMourning_AndBringsNoBread()
    {
        var cfg = _w.Config.DivinePower;
        _target.Griefs.Add(new Grief(99, "Tom", Bond.Friend, 0, 1000));
        Assert.True(new BlessVillagerCommand(_target.Id).Apply(_w.Ctx));
        Assert.Equal((60 + cfg.BlessOneHappiness, 60 + cfg.BlessOneHappiness, 60.0), (_target.Needs.Happiness, _housemate.Needs.Happiness, _neighbour.Needs.Happiness));
        Assert.Empty(_target.Griefs);
        Assert.Equal((50 - cfg.BlessOneCost, 100.0), (_w.State.DivinePower, _w.State.Food));
        Assert.True(cfg.BlessOneCost < cfg.BlessCost);
    }

    [Fact]
    public void Inspiring_LeavesPartOfTheObedience_AfterTheDay()
    {
        var cfg = _w.Config.DivinePower;
        Assert.True(new InspireVillagerCommand(_target.Id).Apply(_w.Ctx));
        Assert.Equal(0.5 + cfg.InspireOneObedience, _target.Traits.Obedience, 9);
        Assert.Equal((long)cfg.InspireDurationHours, _target.InspiredUntilHour);
        Assert.Equal((0.5, 0L), (_housemate.Traits.Obedience, _housemate.InspiredUntilHour));
        Assert.Equal(50 - cfg.InspireOneCost, _w.State.DivinePower);
        Assert.True(cfg.InspireOneCost < cfg.InspireCost);
    }

    /// <summary>QA B05: "Villager 8 is not alive." The feed prints the reason as it is, and nothing when there is none.</summary>
    [Fact]
    public void APowerOnSomeoneWhoJustDied_NamesThem_OrSaysNothing_AndCostsNothing()
    {
        ICommand[] On(int id) => [new SmiteCommand(id), new BlessVillagerCommand(id), new InspireVillagerCommand(id)];
        _target.PendingDeath = DeathCause.Smitten; // struck down earlier in the same hour
        Assert.All(On(_target.Id), c => Assert.False(c.Apply(_w.Ctx)));
        Assert.All(_w.EventsOf<CommandRejected>(), e => Assert.Equal($"{_target.FullName} is no longer alive.", e.Reason));

        _w.Ctx.RemoveVillager(_target);
        Assert.All(On(_target.Id), c => Assert.False(c.Apply(_w.Ctx)));
        Assert.All(_w.EventsOf<CommandRejected>().Skip(3), e => Assert.Empty(e.Reason));
        Assert.Equal((6, 50.0), (_w.EventsOf<CommandRejected>().Count(), _w.State.DivinePower));
    }

    [Fact]
    public void ADecreeThatChangesNothing_IsToldWithTheLawsName()
    {
        Assert.False(new SetLawCommand(NoStealingLaw.Key, false).Apply(_w.Ctx));
        Assert.Equal("No Stealing is not in force.", Assert.Single(_w.EventsOf<CommandRejected>()).Reason);
    }

    [Fact]
    public void WithoutPowerOrATarget_TheyAreRejected()
    {
        _w.State.DivinePower = 5;
        Assert.False(new BlessVillagerCommand(_target.Id).Apply(_w.Ctx));
        Assert.False(new InspireVillagerCommand(_target.Id).Apply(_w.Ctx));
        Assert.False(new BlessVillagerCommand(999).Apply(_w.Ctx));
        Assert.False(new InspireVillagerCommand(999).Apply(_w.Ctx));
        Assert.Equal(4, _w.EventsOf<CommandRejected>().Count());
        Assert.Equal((5.0, 0.5), (_w.State.DivinePower, _target.Traits.Obedience));
    }

    [Fact]
    public void Restraint_CountsThemLikeAnyMiracle()
    {
        var restraint = _w.Config.Verdict!.Restraint;
        using var judge = new RunJudge(_w.Ctx, VerdictEvaluator.CreateDefault(_w.Config.Verdict), restraint.InterventionKinds.ToList(), restraint.MergedKinds.ToList());
        new BlessVillagerCommand(_target.Id).Apply(_w.Ctx);
        new InspireVillagerCommand(_target.Id).Apply(_w.Ctx);
        Assert.Equal(2, InterventionCounter.Count(_w.State.Log, restraint.InterventionKinds.ToList(), restraint.MergedKinds.ToList()));
    }
}
