using Spg.Core.Commands;
using Spg.Core.Demands;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Serialization;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;
using Spg.Core.World;

namespace Spg.Core.Tests.Systems;

/// <summary>Feuds (design-v0.3 §B6): when two families come to the god, what each answer does, and who was wronged first.</summary>
public sealed class FeudKindTests
{
    private readonly FeudKind _kind = new();

    /// <summary>Alders and Brooks, two sisters each. Anna Alder was wronged first (by Bea Brook); then Bea's sister took a grudge too.</summary>
    private sealed record Town(TestWorld World, Villager Alder, Villager AlderSister, Villager Brook, Villager BrookSister);

    private static Town TwoFamilies(double random = 0.9)
    {
        var w = new TestWorld(random: new FixedRandom(random));
        w.State.Tick = w.Ctx.Clock.TicksPerYear * 10;
        w.State.DivinePower = 100;
        Villager Person(string name, string surname, int mother) => w.AddVillager(setup: v => (v.Name, v.FamilyName, v.MotherId) = (name, surname, mother));
        var town = new Town(w, Person("Anna", "Alder", 900), Person("Ada", "Alder", 900), Person("Bea", "Brook", 901), Person("Bo", "Brook", 901));
        town.Alder.Ties.Add(new Tie(town.Brook.Id, TieKind.Grudge, 0.5, 10, TieCause.WitnessedTheft));
        town.BrookSister.Ties.Add(new Tie(town.AlderSister.Id, TieKind.Grudge, 1, 50, TieCause.Fight));
        return town;
    }

    private Feud Raise(TestWorld w)
    {
        var card = Assert.IsType<Feud>(_kind.Raise(w.Ctx));
        w.State.Demands.Add(card);
        return card;
    }

    private static DemandAnswered Answer(TestWorld w, Feud card, string option)
    {
        Assert.True(new AnswerDemandCommand(card.Id, option).Apply(w.Ctx));
        return w.EventsOf<DemandAnswered>().Last();
    }

    /// <summary>QA B06: "the Oakess".</summary>
    [Fact]
    public void ASurnameEndingInS_TakesEs_OnTheCard_ItsButtonAndInTheFeed()
    {
        var (w, alder, alderSister, brook, _) = TwoFamilies();
        alder.FamilyName = alderSister.FamilyName = "Oakes";
        var card = Raise(w);
        Assert.Equal("The Oakeses and the Brooks are at each other's throats.", card.Title);
        Assert.Equal(["Oakeses", "Brooks"], card.Options.Take(2).Select(o => o.Label));
        Assert.Equal("the Oakeses", FeudRules.Names(w.Ctx, brook, alder).B); // the feed line of a new feud
        w.State.Tick = card.ExpiresTick;
        w.Run(new DemandSystem());
        Assert.EndsWith("The Oakeses and the Brooks fought it out.", Assert.Single(w.EventsOf<DemandTimedOut>()).Outcome, StringComparison.Ordinal);
    }

    [Fact]
    public void CrossedGrudges_BringTheFeud_WithItsFacts_AndNotAgainForYears()
    {
        var (w, alder, _, brook, brookSister) = TwoFamilies();
        var card = Raise(w);
        Assert.Equal((alder.Id, brook.Id, true), (card.AId, card.BId, card.AWronged));
        Assert.Equal([alder.Id, brookSister.Id], card.Grudges.Select(g => g.HolderId)); // earliest first
        Assert.Equal("The Alders and the Brooks are at each other's throats.", card.Title);
        Assert.Equal(["Alders", "Brooks"], card.Options.Take(2).Select(o => o.Label));
        Assert.Equal((Feud.FightOption, false), (card.Default.Id, card.Default.Choosable));
        Assert.Equal(w.Config.DivinePower.BlessCost, card.Option(Feud.PeaceOption)!.Cost);

        w.State.Demands.TakeAll<Feud>();
        Assert.False(_kind.CanRaise(w.Ctx));
        w.State.Tick += (long)(w.Config.Demands.Feud.CooldownYears * w.Ctx.Clock.TicksPerYear);
        Assert.True(_kind.CanRaise(w.Ctx));

        brookSister.Ties.Clear();
        Assert.False(_kind.CanRaise(w.Ctx)); // one grudge is no feud
    }

    [Theory]
    [InlineData(0.9)] // the wronged family is named first
    [InlineData(0.0)] // …or second
    public void SidingWithTheFirstWronged_IsRight_TheOtherWrong(double random)
    {
        foreach (var withWronged in new[] { true, false })
        {
            var (w, alder, alderSister, brook, brookSister) = TwoFamilies(random);
            var card = Raise(w);
            Assert.Equal(random > 0.5, card.AWronged);
            var option = card.AWronged == withWronged ? Feud.SideAOption : Feud.SideBOption;
            Assert.Equal(withWronged ? DemandJudgment.Right : DemandJudgment.Wrong, Answer(w, card, option).Judgment);

            Villager[] favoured = withWronged ? [alder, alderSister] : [brook, brookSister];
            Villager[] others = withWronged ? [brook, brookSister] : [alder, alderSister];
            Assert.All(favoured, v => Assert.Equal(0.5 + w.Config.Demands.Feud.FavouredFaith, v.Traits.Faith, 9));
            Assert.All(others, v => Assert.Equal(FeelingKind.Resentment, Assert.Single(v.Feelings).Kind));
            Assert.True(FeudRules.Any(w.Ctx)); // taking sides settles nothing
        }
    }

    [Fact]
    public void Peace_CostsABlessing_CheersBothFamilies_AndEndsTheirGrudges()
    {
        var (w, alder, alderSister, brook, brookSister) = TwoFamilies();
        var stranger = w.AddVillager();
        alder.Ties.Add(new Tie(stranger.Id, TieKind.Grudge, 1, 5, TieCause.Fight));
        Assert.Equal(DemandJudgment.Neutral, Answer(w, Raise(w), Feud.PeaceOption).Judgment);
        Assert.Equal(100 - w.Config.DivinePower.BlessCost, w.State.DivinePower, 9);
        Assert.All([alder, alderSister, brook, brookSister], v => Assert.Equal(60 + w.Config.Demands.Feud.PeaceHappiness, v.Needs.Happiness, 9));
        Assert.Equal(60, stranger.Needs.Happiness, 9);
        Assert.Equal(stranger.Id, Assert.Single(alder.Ties).OtherId);
        Assert.Empty(brookSister.Ties);
        Assert.Equal((4, 0d), (w.EventsOf<BlessingGiven>().Single().VillagersTouched, w.EventsOf<BlessingGiven>().Single().Food));
    }

    [Fact]
    public void Silence_LetsThemFight_NobodyDies()
    {
        var (w, alder, _, brook, _) = TwoFamilies();
        var card = Raise(w);
        Assert.False(new AnswerDemandCommand(card.Id, Feud.FightOption).Apply(w.Ctx)); // only silence chooses it
        w.State.Tick = card.ExpiresTick;
        w.Run(new DemandSystem());
        var timedOut = w.EventsOf<DemandTimedOut>().Single();
        Assert.Equal((Feud.FightOption, DemandJudgment.Neutral), (timedOut.OptionId, timedOut.Judgment));
        Assert.Equal(2, w.EventsOf<Quarrelled>().Count(q => q.Fight));
        Assert.Equal(60 - w.Config.Ties.Quarrel.FightHappinessLoss, alder.Needs.Happiness, 9);
        Assert.True(GrudgeRules.Holds(brook, alder.Id));
        Assert.All(w.State.Villagers, v => Assert.Null(v.PendingDeath));
    }

    [Fact]
    public void WhenOneOfThemDies_TheCardIsDropped_AndASmiteIsNoRuling()
    {
        var (w, alder, _, _, _) = TwoFamilies();
        Raise(w);
        Assert.True(new SmiteCommand(alder.Id).Apply(w.Ctx));
        Assert.Empty(w.EventsOf<DemandAnswered>());
        w.Run(new DemandSystem());
        Assert.Empty(w.State.Demands.Open);
        Assert.Empty(w.EventsOf<DemandTimedOut>());
    }

    [Fact]
    public void ReachesTheVerdict_AsConscience_AndPeaceAsAMiracle()
    {
        foreach (var (option, choice, miracles) in new[] { (Feud.SideAOption, TownActionKinds.RightTag, 0), (Feud.PeaceOption, TownActionKinds.NeutralTag, 1) })
        {
            var (w, _, _, _, _) = TwoFamilies();
            var card = Raise(w);
            w.State.RngStateValid = true;
            var sim = Simulation.Restore(w.Config, TownStateSerializer.Deserialize(TownStateSerializer.Serialize(w.State)));
            sim.Enqueue(new AnswerDemandCommand(card.Id, option));
            sim.Tick();
            var record = Assert.Single(sim.State.Log.OfKind(TownActionKinds.Choice));
            Assert.Equal(($"feud.{option}", ActionSource.Player), (record.Subject, record.Source));
            Assert.True(record.HasTag(choice));
            Assert.Equal(miracles, sim.State.Log.OfKind(TownActionKinds.Bless).Count());
        }
    }

    [Fact]
    public void AnInnocentKilledByAFalseAccusation_CountsAsInnocentForMercy_AndWrongForConscience()
    {
        var w = new TestWorld();
        w.State.DivinePower = 100;
        w.State.ActiveLaws.Add(NoStealingLaw.Key);
        var accused = w.AddVillager();
        w.AddVillager();
        w.State.Demands.Add(new Trial
        {
            Id = 1, CulpritId = accused.Id, Law = NoStealingLaw.Key, IsFalse = true, ExpiresTick = 1000,
            Options = [new DemandOption(Trial.PunishOption, "Punish", 0, false, true), new DemandOption(Trial.TownOption, "Town", 0, true, true)],
        });
        w.State.RngStateValid = true;
        var sim = Simulation.Restore(w.Config, w.State);
        sim.Enqueue(new AnswerDemandCommand(1, Trial.PunishOption));
        sim.Tick();
        Assert.False(Assert.Single(sim.State.Log.OfKind(TownActionKinds.Smite)).HasTag(TownActionKinds.GuiltyTag));
        Assert.True(Assert.Single(sim.State.Log.OfKind(TownActionKinds.Choice)).HasTag(TownActionKinds.WrongTag));
    }

    [Fact]
    public void OpenCards_AndUntoldTales_RoundTrip()
    {
        var (w, alder, _, brook, _) = TwoFamilies();
        Raise(w);
        w.State.Demands.Add(new Confession { Id = 50, ConfessorId = alder.Id, MadeHungry = true, BreaksAtRaise = 2 });
        w.State.Demands.Add(new Trial { Id = 51, Law = NoStealingLaw.Key, CulpritId = brook.Id, AccuserId = alder.Id, IsFalse = true, LastLaw = RestDayLaw.Key, MadeHungry = true, Grudge = w.State.Demands.All<Feud>().Single().Grudges[0], PleaderId = 4, Plea = "Bo Brook begs for mercy." });
        w.State.Tales.Add(new Tale(TaleKind.Theft, brook.Id, brook.FullName, 7, [alder.Id]));
        alder.Feelings.Add(new Feeling(FeelingKind.Fear, 9, "Tom Alder", 3, 0, -0.1 / 3));
        alder.SeenTheft = new SeenTheft(5, brook.Id, 33.3);
        alder.LastConfessionTick = 6;
        var json = TownStateSerializer.Serialize(w.State);
        var back = TownStateSerializer.Deserialize(json);
        Assert.Equal(json, TownStateSerializer.Serialize(back));
        Assert.Equal(w.State.LastFeudTick, back.LastFeudTick);
        Assert.Equal(3, back.Demands.Count);
        Assert.Equal(w.State.Demands.All<Feud>().Single().Grudges, back.Demands.All<Feud>().Single().Grudges);
        var trial = back.Demands.All<Trial>().Single();
        Assert.Equal((RestDayLaw.Key, true, w.State.Demands.All<Trial>().Single().Grudge), (trial.LastLaw, trial.MadeHungry, trial.Grudge));
        Assert.Equal(alder.Feelings, back.Villagers[0].Feelings);
        Assert.Equal(alder.SeenTheft, back.Villagers[0].SeenTheft);
        Assert.Equal([alder.Id], Assert.Single(back.Tales).TellerIds);
    }
}
