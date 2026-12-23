using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.Serialization;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;
using Spg.Core.World;

namespace Spg.Core.Tests.Systems;

/// <summary>Grudges: who may hold one, how long it lasts, what it does when the two meet, and when it is a feud (design-v0.3 §B5 #4).</summary>
public sealed class GrudgeTests
{
    private static readonly TiesConfig Cfg = TestConfig.Default.Ties;
    private readonly TestWorld _w = new(random: new FixedRandom(0));

    private Villager Person(string surname = "Alder", double greed = 0.1, double ageYears = 25) =>
        _w.AddVillager(ageYears: ageYears, setup: v =>
        {
            v.FamilyName = surname;
            v.Traits.Greed = greed;
            v.Activity = Activity.Socialise;
        });

    private void Grudge(Villager holder, Villager target, long since = 0) =>
        holder.Ties.Add(new Tie(target.Id, TieKind.Grudge, 1, since, TieCause.WitnessedTheft));

    private bool Take(Villager holder, Villager target) => GrudgeRules.Take(_w.Ctx, holder, target, TieCause.Fight);

    [Fact]
    public void NobodyHoldsAGrudge_AgainstKinOrAFriend_AndChildrenAreLeftOut()
    {
        var a = Person();
        var partner = Person();
        a.PartnerId = partner.Id;
        partner.PartnerId = a.Id;
        var friend = Person();
        a.Ties.Add(new Tie(friend.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
        var child = Person(ageYears: 8);
        Assert.False(Take(a, partner));
        Assert.False(Take(a, friend));
        Assert.False(Take(a, child));
        Assert.False(Take(child, a));
        Assert.Single(a.Ties);
    }

    [Fact]
    public void ANewOffence_RefreshesAGrudge_KeepingItsDateAndCause()
    {
        var a = Person();
        var b = Person();
        a.Ties.Add(new Tie(b.Id, TieKind.Grudge, 0.2, 5, TieCause.WitnessedTheft));
        _w.State.Tick = 100;
        Assert.True(Take(a, b));
        Assert.Equal(new Tie(b.Id, TieKind.Grudge, 1, 5, TieCause.WitnessedTheft), Assert.Single(a.Ties));
    }

    [Fact]
    public void AtTheCap_TheWeakestGivesWay()
    {
        var a = Person();
        var others = Enumerable.Range(0, Cfg.AdultMaxGrudges).Select(_ => Person()).ToList();
        for (var i = 0; i < others.Count; i++)
        {
            a.Ties.Add(new Tie(others[i].Id, TieKind.Grudge, i == 1 ? 0.3 : 0.8, 0, TieCause.Fight));
        }

        var newcomer = Person();
        Assert.True(Take(a, newcomer));
        Assert.Equal(Cfg.AdultMaxGrudges, a.CountTies(TieKind.Grudge));
        Assert.DoesNotContain(a.Ties, t => t.OtherId == others[1].Id);
        Assert.Equal(others[1].Id, Assert.Single(_w.EventsOf<TieEnded>()).OtherId);
    }

    [Fact]
    public void AGrudge_FadesOverItsOwnYears_LongerThanAFriendship()
    {
        var a = Person();
        Grudge(a, Person());
        var days = (int)Math.Round(Cfg.GrudgeFadeYears * _w.Config.Time.DaysPerYear);
        Assert.True(Cfg.GrudgeFadeYears > Cfg.FadeYears);
        var ties = new TieSystem();
        for (var day = 1; day <= days; day++)
        {
            Assert.Single(a.Ties);
            _w.SetTime(day, 0);
            _w.Run(ties);
        }

        Assert.Empty(a.Ties);
    }

    [Fact]
    public void AGrudge_KeepsTwoPeopleFromBecomingFriends()
    {
        var a = Person();
        var b = Person();
        Grudge(b, a);
        a.Acquaintances.Add(new Acquaintance(b.Id, 1, TieCause.Plaza));
        b.Acquaintances.Add(new Acquaintance(a.Id, 1, TieCause.Plaza));
        _w.SetTime(1, 0);
        _w.Run(new TieSystem());
        Assert.Equal(0, a.CountTies(TieKind.Friend));
    }

    [Theory]
    [InlineData(0, 0, false)]      // calm and modest
    [InlineData(0, 1, false)]      // greedy but calm
    [InlineData(1, 0, false)]      // restless but modest
    [InlineData(1, 1, true)]
    public void MeetingAGrudge_IsAQuarrel_AndAFightOnlyWithGreedInChaos(int restless, int greedy, bool fight)
    {
        var q = Cfg.Quarrel;
        var a = Person(greed: q.FightMinGreed - 0.01);
        var b = Person(greed: q.FightMinGreed - 0.01 + (greedy * 0.01));
        Grudge(a, b);
        _w.State.Chaos = q.FightMinChaos - 1 + restless;
        _w.SetTime(1, Cfg.SampleHours[0]);
        _w.Run(new QuarrelSystem());

        Assert.Equal(new Quarrelled(_w.State.Tick, a.Id, b.Id, fight), Assert.Single(_w.EventsOf<Quarrelled>()));
        Assert.All([a, b], v =>
        {
            Assert.Equal(60 - (fight ? q.FightHappinessLoss : q.HappinessLoss), v.Needs.Happiness, 9);
            Assert.Equal(80 - (fight ? q.FightEnergyLoss : 0), v.Needs.Energy, 9);
            Assert.Null(v.PendingDeath);
        });
        Assert.Equal(fight, GrudgeRules.Holds(b, a.Id));
    }

    [Fact]
    public void NoQuarrel_Apart_Asleep_OrBetweenSamples()
    {
        var a = Person();
        var b = Person();
        Grudge(a, b);
        void Quiet(int hour)
        {
            _w.SetTime(1, hour);
            _w.Run(new QuarrelSystem());
            Assert.Empty(_w.EventsOf<Quarrelled>());
        }

        Quiet(Cfg.SampleHours[0] + 1);
        b.Activity = Activity.Sleep;
        Quiet(Cfg.SampleHours[0]);
        b.Activity = Activity.Socialise;
        b.Tile = new TilePos(a.Tile.X + Cfg.WitnessRange + 1, a.Tile.Y);
        Quiet(Cfg.SampleHours[0]);
    }

    [Fact]
    public void TwoGrudgesBetweenFamilies_InEitherDirection_MakeAFeud_NamedBySurname()
    {
        var (a, aSister, b, bSister) = (Person("Alder"), Person("Alder"), Person("Brook"), Person("Brook"));
        a.MotherId = aSister.MotherId = 900;
        b.MotherId = bSister.MotherId = 901;
        Grudge(a, b, since: 5);
        Assert.False(FeudRules.Any(_w.Ctx));

        Grudge(bSister, aSister, since: 30);
        Assert.True(FeudRules.Any(_w.Ctx));
        var feud = Assert.Single(FeudRules.All(_w.Ctx));
        Assert.Equal([a.Id, bSister.Id], feud.Select(g => g.Holder.Id));

        _w.SetTime(2, 0); // the morning after the second grudge
        FeudRules.AnnounceNew(_w.Ctx);
        var began = Assert.Single(_w.EventsOf<FeudBegan>());
        Assert.Equal(("the Brooks", "the Alders"), (began.AName, began.BName));
        _w.SetTime(3, 0);
        FeudRules.AnnounceNew(_w.Ctx);
        Assert.Single(_w.EventsOf<FeudBegan>());
    }

    [Fact]
    public void WhoeverIsKinToBothSides_CountsForNeither()
    {
        var a = Person("Alder");
        var b = Person("Brook");
        var both = Person("Cotter");
        both.MotherId = a.Id;
        both.FatherId = b.Id;
        Grudge(a, b);
        Assert.Equal(0, FeudRules.SideOf(both, a, b));

        // Two grudges, but one belongs to the child of both.
        var bSister = Person("Brook");
        b.MotherId = bSister.MotherId = 901;
        Grudge(both, bSister);
        Assert.False(FeudRules.Any(_w.Ctx));
    }

    [Fact]
    public void FamiliesWithOneSurname_AreNamedByWhoStandsForThem()
    {
        var a = Person();
        var b = Person();
        Assert.Equal(($"{a.FullName}'s kin", $"{b.FullName}'s kin"), FeudRules.Names(_w.Ctx, a, b));
    }

    [Fact]
    public void Families_AgreeWithAreKin_InARealTown()
    {
        var sim = new Simulation(TestConfig.Default, 7);
        sim.Run(sim.Clock.TicksPerYear * 45);
        var families = new Families(sim.Context);
        foreach (var v in sim.State.Villagers)
        {
            var expected = sim.State.Villagers.Where(o => o == v || FamilyRules.AreKin(v, o)).Select(o => o.Id);
            Assert.Equal(expected.Order(), families.Of(v).Select(o => o.Id).Order());
        }
    }

    [Fact]
    public void ATownFullOfThieves_IsDeterministic_AndSurvivesASaveMidway()
    {
        static Simulation Town()
        {
            var sim = new Simulation(TestConfig.Default, 11);
            foreach (var law in sim.Config.Laws.Definitions)
            {
                sim.Enqueue(new SetLawCommand(law.Id, true));
            }

            // A smite in year 40, so that somebody resents or fears it.
            sim.Run(sim.Clock.TicksPerYear * 40);
            sim.State.DivinePower = 100;
            sim.Enqueue(new SmiteCommand(sim.State.Villagers.MaxBy(v => v.Ties.Count)!.Id));
            return sim;
        }

        // Stop at a moment with an untold tale, a grudge and a feeling in the save (open cards: FeudKindTests).
        var a = Town();
        var from = a.State.Tick;
        while (!a.State.RunEnded && !(a.State.Tales.Count > 0
            && a.State.Villagers.Exists(v => v.CountTies(TieKind.Grudge) > 0) && a.State.Villagers.Exists(v => v.Feelings.Count > 0)))
        {
            a.Tick();
        }

        Assert.False(a.State.RunEnded);
        var b = Town();
        b.Run((int)(a.State.Tick - from));
        var json = TownStateSerializer.Serialize(a.State);
        Assert.Equal(json, TownStateSerializer.Serialize(b.State));

        var restored = Simulation.Restore(TestConfig.Default, TownStateSerializer.Deserialize(json));
        Assert.Equal(json, TownStateSerializer.Serialize(restored.State));
        a.Run(500);
        restored.Run(500);
        Assert.Equal(TownStateSerializer.Serialize(a.State), TownStateSerializer.Serialize(restored.State));
    }
}
