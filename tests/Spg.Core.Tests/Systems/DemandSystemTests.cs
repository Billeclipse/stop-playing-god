using System.Text.Json;
using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>
/// What every demand shares, whatever its kind: the answer command, the countdown and the Demand* events. Prayers are
/// the vehicle here; each kind's own rules have their own tests.
/// </summary>
public sealed class DemandSystemTests
{
    private static TestWorld World()
    {
        var d = TestConfig.Default.Demands;
        var only = d with { FirstAfterYears = 0, MinPopulation = 0, Trial = d.Trial with { Weight = 0 }, Strangers = d.Strangers with { Weight = 0 } };
        var w = new TestWorld(TestConfig.Default with { Demands = only }, new FixedRandom(0));
        var house = w.AddHouse();
        for (var i = 0; i < 7; i++)
        {
            w.AddVillager(homeId: house.Id);
        }

        return w;
    }

    private static Petition Raise(TestWorld w)
    {
        w.Run(new DemandSystem());
        return Assert.Single(w.State.Demands.All<Petition>());
    }

    [Fact]
    public void ARaisedDemand_IsAnnounced_WithItsKindAndSubject_AndHasExactlyOneDefault()
    {
        var w = World();
        var prayer = Raise(w);
        var raised = Assert.Single(w.EventsOf<DemandRaised>());
        Assert.Equal((prayer.Id, Petition.KindName, (int?)prayer.VillagerId, prayer.Title), (raised.DemandId, raised.Kind, raised.SubjectId, raised.Title));
        Assert.Single(prayer.Options, o => o.IsDefault);
        Assert.Equal(Petition.UnansweredOption, prayer.Default.Id);
    }

    [Fact]
    public void Answering_AppliesTheOption_ClosesTheDemand_AndIsAnnounced()
    {
        var w = World();
        var prayer = Raise(w);
        w.State.DivinePower = 100;
        Assert.True(new AnswerDemandCommand(prayer.Id, Petition.GrantOption).Apply(w.Ctx));
        Assert.Equal(0, w.State.Demands.Count);
        var answered = Assert.Single(w.EventsOf<DemandAnswered>());
        Assert.Equal((prayer.Id, Petition.GrantOption), (answered.DemandId, answered.OptionId));
        Assert.Single(w.EventsOf<PetitionGranted>());
    }

    [Theory]
    [InlineData(99, Petition.GrantOption)]            // no such demand
    [InlineData(-1, "nonsense")]                      // no such option
    [InlineData(-1, Petition.UnansweredOption)]       // the default that is not a button
    public void AnAnswerThatIsNotOnTheCard_IsRejected_AndTheCardStaysOpen(int id, string option)
    {
        var w = World();
        var prayer = Raise(w);
        Assert.False(new AnswerDemandCommand(id < 0 ? prayer.Id : id, option).Apply(w.Ctx));
        Assert.Single(w.EventsOf<CommandRejected>());
        Assert.Contains(prayer, w.State.Demands.Open);
        Assert.Empty(w.EventsOf<DemandAnswered>());
    }

    [Fact]
    public void AnAnswerThePowerCannotPayFor_IsRejected_AndTheCardStaysOpen()
    {
        var w = World();
        var prayer = Raise(w);
        w.State.DivinePower = 0;
        Assert.False(new AnswerDemandCommand(prayer.Id, Petition.GrantOption).Apply(w.Ctx));
        Assert.Contains(prayer, w.State.Demands.Open);
    }

    [Fact]
    public void WhenTheCountdownRunsOut_TheDefaultIsApplied_AndAnnouncedAsATimeout()
    {
        var w = World();
        var prayer = Raise(w);
        w.State.Tick = prayer.ExpiresTick;
        w.Run(new DemandSystem());
        Assert.DoesNotContain(prayer, w.State.Demands.Open);
        var timedOut = Assert.Single(w.EventsOf<DemandTimedOut>());
        Assert.Equal((prayer.Id, Petition.UnansweredOption), (timedOut.DemandId, timedOut.OptionId));
        Assert.Single(w.EventsOf<PetitionLapsed>());
    }

    [Fact]
    public void ADemandWhoseSubjectDied_IsDropped_Unjudged()
    {
        var w = World();
        var prayer = Raise(w);
        w.State.Villagers.RemoveAll(v => v.Id == prayer.VillagerId);
        w.Ctx.BeginTick();
        w.Run(new DemandSystem());
        Assert.Single(w.EventsOf<DemandDropped>(), e => e.DemandId == prayer.Id);
        Assert.Empty(w.EventsOf<PetitionLapsed>());
        Assert.Empty(w.EventsOf<DemandTimedOut>());
    }

    [Fact]
    public void TheGrantPetitionAlias_AnswersWithTheGrantOption()
    {
        var w = World();
        var prayer = Raise(w);
        w.State.DivinePower = 100;
        Assert.True(new AnswerDemandCommand(prayer.Id, Petition.GrantOption).Apply(w.Ctx));
        Assert.Equal(Petition.GrantOption, Assert.Single(w.EventsOf<DemandAnswered>()).OptionId);
    }

    [Fact]
    public void MaxOpenBelowOne_IsReported()
    {
        var c = TestConfig.Default with { Demands = TestConfig.Default.Demands with { MaxOpen = 0 } };
        Assert.Contains(c.Validate(), e => e.Contains("demands.maxOpen", StringComparison.Ordinal));
    }

    [Fact]
    public void AnUnknownKeyInDemandsJson_IsAnError()
    {
        var demands = ConfigLoader.ReadResource(ConfigLoader.DemandsResource).Replace("\"maxOpen\":", "\"typo\": 1, \"maxOpen\":");
        Assert.ThrowsAny<JsonException>(() => ConfigLoader.Load(ConfigLoader.ReadResource(ConfigLoader.BalanceResource), demandsJson: demands));
    }
}
