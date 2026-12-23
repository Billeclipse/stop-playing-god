using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>Witnesses, one-hop gossip, and what a violent death does to those who loved or merely saw it (design-v0.3 §B5 #3).</summary>
public sealed class TaleSystemTests
{
    private static readonly TiesConfig Cfg = TestConfig.Default.Ties;
    private readonly TestWorld _w = new(random: new FixedRandom(0)); // 0: every chance succeeds
    private readonly TaleSystem _tales = new();

    public TaleSystemTests()
    {
        _w.State.ActiveLaws.Add(NoStealingLaw.Key);
        _w.SetTime(day: 1, hour: 12);
    }

    /// <summary>A smite makes the whole town a little more obedient (v0.1).</summary>
    private double AfterASmite => 0.5 + _w.Config.DivinePower.SmiteObedienceGain;

    private TilePos Stockpile => _w.Ctx.Layout.Stockpile;

    private Villager Person(int distance = 50, double greed = 0.1, Activity activity = Activity.Socialise, double ageYears = 25) =>
        _w.AddVillager(ageYears: ageYears, setup: v =>
        {
            v.Tile = new TilePos(Stockpile.X + distance, Stockpile.Y);
            v.Traits.Greed = greed;
            v.Activity = activity;
        });

    private Villager Thief()
    {
        var thief = Person(distance: 0, greed: 0.9, activity: Activity.StealFood);
        LawComplianceSystem.RecordBreak(_w.Ctx, thief, NoStealingLaw.Key);
        return thief;
    }

    private static void Befriend(Villager a, Villager b)
    {
        a.Ties.Add(new Tie(b.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
        b.Ties.Add(new Tie(a.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
    }

    private void NextMorning()
    {
        foreach (var v in _w.State.Villagers)
        {
            v.Activity = Activity.Idle;
        }

        _w.SetTime(day: 2, hour: Cfg.SampleHours[0]);
        _w.Run(_tales);
    }

    [Fact]
    public void OnlyAwakePeopleWithinRange_WitnessATheft()
    {
        var thief = Thief();
        var near = Person(Cfg.WitnessRange);
        Person(Cfg.WitnessRange + 1);
        Person(1, activity: Activity.Sleep);
        _w.Run(_tales);

        Assert.Equal([near.Id], Assert.Single(_w.EventsOf<ActWitnessed>()).WitnessIds);
        Assert.Equal(new Tie(thief.Id, TieKind.Grudge, 1, _w.State.Tick, TieCause.WitnessedTheft), Assert.Single(near.Ties));
    }

    [Fact]
    public void WithoutTheLaw_TakingFoodIsNoTale()
    {
        _w.State.ActiveLaws.Clear();
        Person(0, activity: Activity.StealFood);
        Person(1);
        _w.Run(_tales);
        Assert.Empty(_w.State.Tales);
    }

    [Fact]
    public void WitnessesTellTheirFriendsTheNextDay_AndTheTaleStopsThere()
    {
        var thief = Thief();
        var witness = Person(1);
        var friend = Person();
        var friendOfFriend = Person();
        Befriend(witness, friend);
        Befriend(friend, friendOfFriend);
        _w.Run(_tales);
        Assert.DoesNotContain(friend.Ties, t => t.Kind == TieKind.Grudge);

        NextMorning();
        Assert.Equal(TieCause.HeardOfTheft, Assert.Single(friend.Ties, t => t.Kind == TieKind.Grudge).Cause);
        Assert.Equal([new Telling(witness.Id, friend.Id)], Assert.Single(_w.EventsOf<TaleSpread>()).Told);

        _w.SetTime(day: 3, hour: Cfg.SampleHours[0]);
        _w.Run(_tales);
        Assert.DoesNotContain(friendOfFriend.Ties, t => t.Kind == TieKind.Grudge);
        Assert.Empty(_w.State.Tales);
        Assert.Contains(thief, _w.State.Villagers);
    }

    [Fact]
    public void TheGreedy_Children_AndKin_TakeNoTheftToHeart()
    {
        var thief = Thief();
        var greedy = Person(1, greed: Cfg.Theft.HonestMaxGreed + 0.01);
        var child = Person(1, ageYears: 8);
        var sister = Person(1);
        sister.MotherId = thief.MotherId = 999;
        _w.Run(_tales);
        Assert.All([greedy, child, sister], v => Assert.Empty(v.Ties));
    }

    [Fact]
    public void AFriendWhoStole_CostsFriendship_NotAGrudge()
    {
        var thief = Thief();
        var friend = Person(1);
        Befriend(thief, friend);
        _w.Run(_tales);
        Assert.Equal((TieKind.Friend, 1 - Cfg.Theft.FriendStrain), (friend.Ties[0].Kind, friend.Ties[0].Strength));
        Assert.Equal(friend.Ties[0].Strength, thief.Ties[0].Strength);
        Assert.Equal(friend.Id, thief.SeenTheft!.FriendId);

        _w.Run(_tales);
        _w.Run(_tales);
        Assert.Empty(friend.Ties);
        Assert.Empty(thief.Ties);
    }

    [Theory]
    [InlineData(1, 20, 1)]
    [InlineData(3, 20, 2)] // a repeat offender
    [InlineData(1, 90, 2)] // a hungry witness
    [InlineData(3, 90, 4)]
    public void TheftGrudges_ComeByChance_MoreForRepeatOffendersAndTheHungry_AndHalfForHearsay(int breaks, double hunger, double factor)
    {
        // Just below and just above the expected chance, for a witness and for the friend who hears of it.
        foreach (var (share, seen) in new[] { (1.0, true), (Cfg.HearsayShare, false) })
        {
            foreach (var (offset, expected) in new[] { (-0.0001, true), (0.0001, false) })
            {
                var w = new TestWorld(random: new FixedRandom((Cfg.Theft.Chance * factor * share) + offset));
                w.State.ActiveLaws.Add(NoStealingLaw.Key);
                w.SetTime(1, 12);
                var stockpile = w.Ctx.Layout.Stockpile;
                var thief = w.AddVillager(setup: v => { v.Tile = stockpile; v.Activity = Activity.StealFood; });
                for (var i = 0; i < breaks; i++)
                {
                    LawComplianceSystem.RecordBreak(w.Ctx, thief, NoStealingLaw.Key);
                }

                var witness = w.AddVillager(setup: v => { v.Tile = stockpile; v.Activity = Activity.Eat; v.Traits.Greed = seen ? 0.1 : 0.9; v.Needs.Hunger = seen ? hunger : 20; });
                var friend = w.AddVillager(setup: v => { v.Tile = new TilePos(stockpile.X + 40, stockpile.Y); v.Traits.Greed = 0.1; v.Needs.Hunger = seen ? 20 : hunger; });
                Befriend(witness, friend);
                var tales = new TaleSystem();
                w.Run(tales);
                thief.Activity = Activity.Idle;
                w.SetTime(2, Cfg.SampleHours[0]);
                w.Run(tales);
                Assert.Equal(expected, (seen ? witness : friend).Ties.Exists(t => t.Kind == TieKind.Grudge));
            }
        }
    }

    [Fact]
    public void ASmite_IsResentedByThoseWhoLovedTheVictim_AndFearedByStrangersWhoSawIt()
    {
        var victim = Person(0);
        var farFriend = Person();
        Befriend(victim, farFriend);
        var farChild = Person();
        farChild.MotherId = victim.Id;
        var stranger = Person(1);
        var absent = Person();
        Smite(victim);

        Assert.All([farFriend, farChild], v => Assert.Equal((0.5 - Cfg.Resentment.FaithLoss, AfterASmite - Cfg.Resentment.ObedienceLoss), (v.Traits.Faith, v.Traits.Obedience)));
        Assert.Equal((0.5, AfterASmite + Cfg.Fear.ObedienceGain), (stranger.Traits.Faith, stranger.Traits.Obedience));
        Assert.Empty(absent.Feelings);
    }

    [Fact]
    public void NewsOfADeath_MovesFriendsOfWitnessesHalfAsMuch_OneFeelingPerDeath()
    {
        var victim = Person(0);
        var mourner = Person(1);
        Befriend(victim, mourner);
        var stranger = Person(1);
        var heardFromMourner = Person();
        var heardFromStranger = Person();
        var heardFromBoth = Person();
        Befriend(mourner, heardFromMourner);
        Befriend(stranger, heardFromStranger);
        Befriend(stranger, heardFromBoth);
        Befriend(mourner, heardFromBoth);
        Smite(victim);
        _w.Ctx.RemoveVillager(victim);
        NextMorning();

        Assert.All([heardFromMourner, heardFromBoth], v =>
        {
            Assert.Equal(FeelingKind.Resentment, Assert.Single(v.Feelings).Kind);
            Assert.Equal(0.5 - (Cfg.Resentment.FaithLoss * Cfg.HearsayShare), v.Traits.Faith, 9);
        });
        Assert.Equal(AfterASmite + (Cfg.Fear.ObedienceGain * Cfg.HearsayShare), heardFromStranger.Traits.Obedience, 9);
        Assert.Single(mourner.Feelings);
    }

    [Theory]
    [InlineData(0.5, 0.5)]
    [InlineData(0.05, 0.02)] // the floor stops part of the loss: only that part comes back
    public void Resentment_WearsOff_GivingBackExactlyWhatItTook_AndKeepsWhatWasGainedMeanwhile(double faith, double obedience)
    {
        var v = Person();
        (v.Traits.Faith, v.Traits.Obedience) = (faith, obedience);
        Assert.True(FeelingSystem.Resent(_w.Ctx, v, 99, "Tom Alder", 1));
        Assert.False(FeelingSystem.Resent(_w.Ctx, v, 99, "Tom Alder", 1));
        Assert.Equal(Math.Max(0, faith - Cfg.Resentment.FaithLoss), v.Traits.Faith, 9);
        v.Traits.Faith += 0.2; // worship

        var days = (int)Math.Round(Cfg.Resentment.Years * _w.Config.Time.DaysPerYear);
        for (var day = 0; day < days; day++)
        {
            Assert.Single(v.Feelings);
            _w.SetTime(2 + day, 0);
            _w.Run(new FeelingSystem());
        }

        Assert.Empty(v.Feelings);
        Assert.Equal(faith + 0.2, v.Traits.Faith, 9);
        Assert.Equal(obedience, v.Traits.Obedience, 9);
    }

    [Fact]
    public void Fear_WearsOff_WithinAYear()
    {
        var v = Person();
        v.Traits.Obedience = 0.98;
        FeelingSystem.Frighten(_w.Ctx, v, 99, "Tom Alder", 1);
        Assert.Equal(1, v.Traits.Obedience, 9);
        for (var day = 0; day < _w.Config.Time.DaysPerYear; day++)
        {
            _w.SetTime(2 + day, 0);
            _w.Run(new FeelingSystem());
        }

        Assert.Equal(0.98, v.Traits.Obedience, 9);
        Assert.Empty(v.Feelings);
    }

    private void Smite(Villager victim)
    {
        _w.State.DivinePower = 100;
        Assert.True(new SmiteCommand(victim.Id).Apply(_w.Ctx));
    }
}
