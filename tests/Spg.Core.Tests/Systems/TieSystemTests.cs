using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Serialization;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>Friendships: they form in company, wear off without it, and nobody has more than they can keep.</summary>
public sealed class TieSystemTests
{
    private static readonly TiesConfig Cfg = TestConfig.Default.Ties;

    // 0.5 always picks the second of two people, so a pair meets at every sampled hour.
    private readonly TestWorld _w = new(random: new FixedRandom(0.5));
    private readonly TieSystem _ties = new();

    private Villager Person(Activity activity = Activity.Socialise, double greed = 0.5, double ageYears = 25) =>
        _w.AddVillager(ageYears: ageYears, setup: v =>
        {
            v.Activity = activity;
            v.Traits.Greed = greed;
            v.Traits.Obedience = greed;
        });

    private void Days(int from, int count)
    {
        for (var tick = from * 24L; tick < (from + count) * 24L; tick++)
        {
            _w.State.Tick = tick;
            _w.Run(_ties);
        }
    }

    private void Befriend(Villager a, Villager b, double strength = 1)
    {
        a.Ties.Add(new Tie(b.Id, TieKind.Friend, strength, 0, TieCause.Plaza));
        b.Ties.Add(new Tie(a.Id, TieKind.Friend, strength, 0, TieCause.Plaza));
    }

    [Theory]
    [InlineData(1.0, 3)] // unlike: a year
    [InlineData(0.1, 2)] // alike: eight months
    public void DailyCompany_MakesFriends_AndLikePeopleFaster(double otherGreed, int formsOnDay)
    {
        var a = Person(Activity.GatherFood, greed: 0);
        var b = Person(Activity.GatherFood, otherGreed);
        Days(0, formsOnDay);
        Assert.Empty(a.Ties);

        Days(formsOnDay, 1);
        Assert.Equal(new Tie(b.Id, TieKind.Friend, 1, formsOnDay * 24, TieCause.Fields), Assert.Single(a.Ties) with { Strength = 1 });
        Assert.Equal(a.Id, Assert.Single(b.Ties).OtherId);
        Assert.Empty(a.Acquaintances);
        Assert.Empty(b.Acquaintances);
        Assert.Single(_w.EventsOf<TieFormed>());
    }

    [Fact]
    public void DifferentPlaces_OrDifferentFields_MakeNoAcquaintances()
    {
        Person(Activity.Socialise);
        Person(Activity.Worship);
        Person(Activity.GatherFood);
        Person(Activity.GatherFood).Tile = new TilePos(_w.Ctx.Layout.Width - 1, 0);
        Person(Activity.Eat);
        Person(Activity.Sleep); // homeless: no house to share
        Days(0, 4);
        Assert.All(_w.State.Villagers, v => Assert.Empty(v.Acquaintances));
    }

    [Fact]
    public void SharingAHouse_Counts_ButOnlyThatHouse()
    {
        var a = Person(Activity.Sleep);
        var b = Person(Activity.Idle);
        var other = Person(Activity.Sleep);
        a.HomeId = b.HomeId = _w.AddHouse().Id;
        other.HomeId = _w.AddHouse().Id;
        Days(0, 4);
        Assert.Equal(TieCause.Home, Assert.Single(a.Ties).Cause);
        Assert.Empty(other.Ties);
    }

    [Fact]
    public void Family_NeverBecomesFriends_AndAFriendWhoMarriesInStopsBeingATie()
    {
        var a = Person();
        var b = Person();
        b.MotherId = a.Id;
        Days(0, 4);
        Assert.Empty(a.Ties);
        Assert.Empty(a.Acquaintances);

        b.MotherId = null;
        Befriend(a, b);
        a.PartnerId = b.Id;
        b.PartnerId = a.Id;
        Days(4, 1);
        Assert.Empty(a.Ties);
        Assert.Empty(b.Ties);
        Assert.Single(_w.EventsOf<TieEnded>());
    }

    [Fact]
    public void WithoutContact_AFriendshipIsGone_AfterTheFadeYears()
    {
        var a = Person(Activity.Socialise);
        var b = Person(Activity.Worship);
        Befriend(a, b);
        var days = (int)Math.Round(Cfg.FadeYears * _w.Config.Time.DaysPerYear);
        Days(1, days - 1);
        Assert.Equal(1.0 / days, Assert.Single(a.Ties).Strength, 6);
        Assert.Empty(_w.EventsOf<TieEnded>());

        Days(days, 1);
        Assert.Empty(a.Ties);
        Assert.Empty(b.Ties);
        Assert.Single(_w.EventsOf<TieEnded>());
    }

    [Theory]
    [InlineData(25, 4)]
    [InlineData(5, 2)]
    public void AtTheCap_TheWeakestFriendshipGivesWay_ButOnlyIfItHasBegunToFade(double ageYears, int cap)
    {
        var v = Person(Activity.Eat, ageYears: ageYears);
        var friends = Enumerable.Range(0, cap).Select(_ => Person(Activity.Eat)).ToList();
        friends.ForEach(f => Befriend(v, f));
        var newcomer = Person(Activity.Eat);
        v.Acquaintances.Add(new Acquaintance(newcomer.Id, 1, TieCause.Plaza));
        Assert.Equal(cap, TieSystem.MaxFriends(Cfg, v));

        Days(1, 1); // every friendship is at full strength: nobody gives way
        Assert.Equal(friends.Select(f => f.Id), v.Ties.Select(t => t.OtherId));

        var weakest = friends[1];
        for (var i = 0; i < cap; i++)
        {
            v.Ties[i] = v.Ties[i] with { Strength = i == 1 ? 0.3 : 0.6 };
        }

        v.Acquaintances[0] = v.Acquaintances[0] with { Affinity = 1 };
        Days(2, 1);
        Assert.Equal(cap, v.CountTies(TieKind.Friend));
        Assert.Contains(v.Ties, t => t.OtherId == newcomer.Id);
        Assert.Equal(v.Id, Assert.Single(newcomer.Ties).OtherId);
        Assert.DoesNotContain(v.Ties, t => t.OtherId == weakest.Id);
        Assert.Empty(weakest.Ties);
        Assert.Equal(weakest.Id, Assert.Single(_w.EventsOf<TieEnded>()).OtherId);
    }

    [Fact]
    public void TheAcquaintanceList_IsCapped_AndSomeoneBarelyKnownMakesRoom()
    {
        var v = Person(greed: 0);
        for (var i = 0; i < Cfg.MaxAcquaintances; i++)
        {
            v.Acquaintances.Add(new Acquaintance(1000 + i, i == 2 ? 0.01 : 0.9, TieCause.Plaza));
        }

        var b = Person();
        _w.SetTime(0, Cfg.SampleHours[0]);
        _w.Run(_ties);
        Assert.Equal(Cfg.MaxAcquaintances, v.Acquaintances.Count);
        Assert.Equal(b.Id, v.Acquaintances[2].OtherId);
    }

    [Fact]
    public void TheDead_LeaveNoTiesBehind()
    {
        var a = Person();
        var b = Person();
        var c = Person();
        Befriend(a, b);
        a.Ties.Add(new Tie(b.Id, TieKind.Grudge, 1, 0, TieCause.Fight));
        c.Acquaintances.Add(new Acquaintance(b.Id, 0.5, TieCause.Plaza));
        b.PendingDeath = DeathCause.Smitten;
        DeathSystem.ResolvePendingDeaths(_w.Ctx);
        Assert.Empty(a.Ties);
        Assert.Empty(c.Acquaintances);
        Assert.Equal(2, _w.EventsOf<TieEnded>().Count());
    }

    [Theory]
    [InlineData(Activity.Socialise, true)]
    [InlineData(Activity.GatherFood, true)]
    [InlineData(Activity.Worship, true)]
    [InlineData(Activity.Sleep, false)]
    public void FriendsWhoMeetOutside_Chat_AndBothAreHappier(Activity activity, bool chats)
    {
        var home = _w.AddHouse().Id;
        var a = Person(activity);
        var b = Person(activity);
        a.HomeId = b.HomeId = home;
        Befriend(a, b, 0.5);
        _w.SetTime(0, Cfg.SampleHours[0]);
        _w.Run(_ties);
        var gain = chats ? Cfg.ChatterHappiness : 0;
        Assert.Equal(60 + gain, a.Needs.Happiness, 6);
        Assert.Equal(60 + gain, b.Needs.Happiness, 6);
        Assert.Equal(chats ? 1 : 0, _w.EventsOf<FriendsChatted>().Count());
        Assert.True(a.Ties[0].Strength > 0.5);
        Assert.Equal(a.Ties[0].Strength, b.Ties[0].Strength);
    }

    [Fact]
    public void TheSameSeed_MakesTheSameTies_AndASaveInTheMiddleChangesNothing()
    {
        Simulation Run(int years)
        {
            var sim = new Simulation(TestConfig.Default, 77);
            sim.Run(sim.Clock.TicksPerYear * years);
            return sim;
        }

        var one = Run(30);
        Assert.Contains(one.State.Villagers, v => v.Ties.Count > 0);
        Assert.Contains(one.State.Villagers, v => v.Acquaintances.Count > 0);
        var expected = TownStateSerializer.Serialize(one.State);
        Assert.Equal(expected, TownStateSerializer.Serialize(Run(30).State));

        var half = Run(25);
        Assert.Contains(half.State.Villagers, v => v.Ties.Count > 0);
        var resumed = Simulation.Restore(TestConfig.Default, TownStateSerializer.Deserialize(TownStateSerializer.Serialize(half.State)));
        resumed.Run(resumed.Clock.TicksPerYear * 5);
        Assert.Equal(expected, TownStateSerializer.Serialize(resumed.State));
    }

    [Fact]
    public void InARealTown_FriendshipsAreMutual_AndWithinTheCaps()
    {
        var sim = new Simulation(TestConfig.Default, 78);
        for (var year = 0; year < 45; year++)
        {
            sim.Run(sim.Clock.TicksPerYear);
            foreach (var v in sim.State.Villagers)
            {
                Assert.True(v.CountTies(TieKind.Friend) <= TieSystem.MaxFriends(Cfg, v));
                Assert.True(v.Acquaintances.Count <= Cfg.MaxAcquaintances);
                Assert.All(v.Ties, t => Assert.Contains(sim.Context.FindVillager(t.OtherId)!.Ties, back => back.OtherId == v.Id && back.Strength == t.Strength));
            }
        }
    }

    [Fact]
    public void TiesAndGriefs_RoundTrip()
    {
        var a = Person();
        a.Ties.Add(new Tie(7, TieKind.Friend, 1.0 / 3, 5, TieCause.Temple));
        a.Ties.Add(new Tie(8, TieKind.Grudge, 0.7, 6, TieCause.WitnessedTheft));
        a.Acquaintances.Add(new Acquaintance(9, 0.1 + 0.2, TieCause.Home));
        a.Griefs.Add(new Grief(3, "Tom Alder", Bond.Partner, 4, 99));
        a.TempleVisitDue = true;
        a.TempleVisitUntilHour = 12;
        var back = TownStateSerializer.Deserialize(TownStateSerializer.Serialize(_w.State)).Villagers[0];
        Assert.Equal(a.Ties, back.Ties);
        Assert.Equal(a.Acquaintances, back.Acquaintances);
        Assert.Equal(a.Griefs, back.Griefs);
        Assert.True(back.TempleVisitDue);
        Assert.Equal(12, back.TempleVisitUntilHour);
    }
}
