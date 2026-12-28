using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Serialization;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>Prayers: when they are raised, what makes one a need, what granting and ignoring do.</summary>
public sealed class PetitionSystemTests
{
    /// <summary>
    /// Demands from the first tick, no population floor, and only prayers (trials and strangers weigh 0). The cadence can
    /// be fixed to <paramref name="intervalYears"/> at every town size.
    /// </summary>
    private static GameConfig Eager(Func<PetitionsConfig, PetitionsConfig>? tweak = null, double? intervalYears = null, double? jitter = null, int minPopulation = 0)
    {
        var d = TestConfig.Default.Demands;
        var prayer = tweak?.Invoke(d.Prayer) ?? d.Prayer;
        var demands = d with
        {
            FirstAfterYears = 0,
            MinPopulation = minPopulation,
            IntervalYearsAtMin = intervalYears ?? d.IntervalYearsAtMin,
            IntervalYearsAtMax = intervalYears ?? d.IntervalYearsAtMax,
            IntervalJitter = jitter ?? d.IntervalJitter,
            Prayer = prayer,
            Trial = d.Trial with { Weight = 0 },
            Strangers = d.Strangers with { Weight = 0 },
        };
        return TestConfig.Default with { Demands = demands };
    }

    /// <summary>A world whose random always rolls 0: the first possible kind, a whim whenever one is possible, the first petitioner.</summary>
    private static TestWorld World(GameConfig? config = null) => new(config ?? Eager(), new FixedRandom(0));

    private static Petition Raise(TestWorld w)
    {
        w.Run(new DemandSystem());
        return Assert.Single(w.State.Demands.All<Petition>());
    }

    private static Villager Crowded(TestWorld w, int residents = 6)
    {
        var house = w.AddHouse();
        var first = w.AddVillager(homeId: house.Id);
        for (var i = 1; i < residents; i++)
        {
            w.AddVillager(homeId: house.Id);
        }

        return first;
    }

    [Fact]
    public void NoPrayer_BeforeTheFirstYears_OrBelowTheMinimumPopulation()
    {
        var early = new TestWorld(random: new FixedRandom(0));
        Crowded(early, 10);
        early.Run(new DemandSystem());
        Assert.Empty(early.State.Demands.All<Petition>());

        var small = World(Eager(minPopulation: 50));
        Crowded(small);
        small.Run(new DemandSystem());
        Assert.Empty(small.State.Demands.All<Petition>());
    }

    [Fact]
    public void ACrowdedHouse_PraysForAHouse_AndThatIsANeed()
    {
        var w = World();
        var first = Crowded(w);
        var prayer = Raise(w);
        Assert.Equal(PetitionKind.House, prayer.Kind);
        Assert.True(prayer.Deserved);
        Assert.Equal(first.Id, prayer.VillagerId);
        Assert.Equal(w.Config.Demands.Prayer.HouseCost, prayer.Cost);
        Assert.Equal("6 live in their house for 5.", prayer.Detail);
        Assert.Contains(first.FullName, prayer.Title, StringComparison.Ordinal);
        Assert.Single(w.EventsOf<PetitionRaised>());
    }

    [Fact]
    public void AGreedyVillagerWithRoom_PraysForAHouse_AndThatIsAWhim()
    {
        var w = World();
        var house = w.AddHouse();
        w.AddVillager(homeId: house.Id, setup: v => v.Traits.Greed = 0.9);
        var prayer = Raise(w);
        Assert.Equal(PetitionKind.House, prayer.Kind);
        Assert.False(prayer.Deserved);
        Assert.Equal("1 lives in their house for 5.", prayer.Detail);
    }

    [Fact]
    public void NoHousePrayer_WhenTheValleyIsFull()
    {
        var w = World();
        var crowded = Crowded(w);
        foreach (var plot in w.Ctx.Layout.HousePlots)
        {
            w.State.Houses.Add(new House { Id = w.State.NextHouseId++, Capacity = 5, Tile = plot });
        }

        w.Run(new DemandSystem());
        Assert.DoesNotContain(w.State.Demands.All<Petition>(), p => p.Kind == PetitionKind.House);
        Assert.NotNull(crowded);
    }

    [Fact]
    public void AHungryVillager_PraysForFood_AsANeed_AFedGreedyOne_AsAWhim()
    {
        var hungry = World();
        hungry.AddVillager(setup: v => v.Needs.Hunger = 70);
        var need = Raise(hungry);
        Assert.Equal(PetitionKind.Food, need.Kind);
        Assert.True(need.Deserved);
        Assert.Equal(hungry.Config.DivinePower.BlessCost, need.Cost);
        Assert.Equal("Hunger 70 of 100.", need.Detail);

        var greedy = World();
        greedy.AddVillager(setup: v => v.Traits.Greed = 0.9);
        var whim = Raise(greedy);
        Assert.Equal(PetitionKind.Food, whim.Kind);
        Assert.False(whim.Deserved);
    }

    [Fact]
    public void ARecentLawBreaker_AsksToLiftThatLaw_AsAWhim_AnUnhappyKeeper_AsANeed()
    {
        var breaker = World();
        breaker.State.ActiveLaws.Add(WorshipLaw.Key);
        breaker.AddVillager(setup: v => { v.LastLawBroken = WorshipLaw.Key; v.LastLawBrokenTick = 0; v.LawsBroken = 1; });
        var whim = Raise(breaker);
        Assert.Equal(PetitionKind.Repeal, whim.Kind);
        Assert.Equal(WorshipLaw.Key, whim.Law);
        Assert.False(whim.Deserved);
        Assert.Equal(0, whim.Cost);

        var keeper = World();
        keeper.State.ActiveLaws.Add(RestDayLaw.Key);
        keeper.AddVillager(setup: v => v.Needs.Happiness = 20);
        var need = Raise(keeper);
        Assert.Equal(PetitionKind.Repeal, need.Kind);
        Assert.Equal(RestDayLaw.Key, need.Law);
        Assert.True(need.Deserved);
        Assert.Contains("Rest Day", need.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void NobodyWithAnythingToAsk_MeansNoPrayer_AndChildrenNeverPray()
    {
        var w = World();
        w.AddVillager();
        w.AddVillager(ageYears: 5, setup: v => { v.Needs.Hunger = 90; v.Traits.Greed = 1; });
        w.Run(new DemandSystem());
        Assert.Empty(w.State.Demands.All<Petition>());
        Assert.True(w.State.NextDemandTick > w.State.Tick);
    }

    [Fact]
    public void SomeoneStruckDownThisTick_DoesNotPray()
    {
        var w = World();
        w.AddVillager(setup: v => { v.Needs.Hunger = 90; v.PendingDeath = DeathCause.Smitten; });
        w.Run(new DemandSystem());
        Assert.Empty(w.State.Demands.All<Petition>());
        Assert.Empty(w.EventsOf<PetitionRaised>());
    }

    /// <summary>The most prayers the timing alone lets be open at once (no cap).</summary>
    private static int OpenAtOnceByTiming(double openYears, double intervalYears, double jitter) =>
        Math.Max(1, (int)Math.Ceiling(openYears / (intervalYears * (1 - jitter))));

    [Fact]
    public void ADuePrayer_WaitsWhileMaxOpenDemandsAreOpen()
    {
        var cfg = Eager(p => p with { OpenYears = 2.5 }, intervalYears: 1, jitter: 0);
        var w = new TestWorld(cfg with { Demands = cfg.Demands with { MaxOpen = 2 } }, new FixedRandom(0));
        for (var i = 0; i < 12; i++)
        {
            w.AddVillager(setup: v => v.Traits.Greed = 0.9);
        }

        var system = new DemandSystem();
        var most = 0;
        for (var tick = 0; tick < w.Ctx.Clock.TicksPerYear * 8; tick++)
        {
            w.State.Tick = tick;
            w.Run(system);
            most = Math.Max(most, w.State.Demands.Count);
        }

        Assert.Equal(2, most);
    }

    [Theory]
    [InlineData(1, 0, 2.5)]
    [InlineData(1, 0.5, 2.5)]
    [InlineData(4, 0.3, 2.5)]
    public void AsManyPrayersOpenAsTheTimingAllows_NeverMore_AndOnePrayerPerVillager(double meanIntervalYears, double jitter, double openYears)
    {
        // With no effective cap (maxOpen 99) the count below is reached, and bounded, by the timing alone.
        var cfg = Eager(p => p with { OpenYears = openYears }, intervalYears: meanIntervalYears, jitter: jitter);
        var w = new TestWorld(cfg with { Demands = cfg.Demands with { MaxOpen = 99 } }, new FixedRandom(0));
        for (var i = 0; i < 12; i++)
        {
            w.AddVillager(setup: v => v.Traits.Greed = 0.9);
        }

        var system = new DemandSystem();
        var most = 0;
        for (var tick = 0; tick < w.Ctx.Clock.TicksPerYear * 12; tick++)
        {
            w.State.Tick = tick;
            w.Run(system);
            most = Math.Max(most, w.State.Demands.All<Petition>().Count);
            Assert.Equal(w.State.Demands.All<Petition>().Count, w.State.Demands.All<Petition>().Select(p => p.VillagerId).Distinct().Count());
        }

        // FixedRandom(0) rolls the shortest interval every time – the worst case the bound is about.
        Assert.Equal(OpenAtOnceByTiming(openYears, meanIntervalYears, jitter), most);
    }

    [Fact]
    public void AnUnansweredNeed_Lapses_AndCostsTheHouseholdHappinessAndFaith()
    {
        var w = World();
        var first = Crowded(w);
        var prayer = Raise(w);
        var housemate = w.State.Villagers[1];
        var outsider = w.AddVillager();
        var cfg = w.Config.Demands.Prayer;

        w.State.Tick = prayer.ExpiresTick - 1;
        w.Run(new DemandSystem());
        Assert.Contains(prayer, w.State.Demands.All<Petition>());
        Assert.Empty(w.EventsOf<PetitionLapsed>());

        w.State.Tick = prayer.ExpiresTick;
        w.Run(new DemandSystem());
        Assert.DoesNotContain(prayer, w.State.Demands.All<Petition>());
        var lapsed = Assert.Single(w.EventsOf<PetitionLapsed>());
        Assert.True(lapsed.Deserved);
        Assert.Contains(first.FullName, lapsed.Outcome, StringComparison.Ordinal);
        Assert.Equal(60 - cfg.LapsedNeedHappinessLoss, first.Needs.Happiness, 6);
        Assert.Equal(0.5 - cfg.LapsedNeedFaithLoss, housemate.Traits.Faith, 6);
        Assert.Equal(60, outsider.Needs.Happiness, 6);
    }

    [Fact]
    public void AnIgnoredWhim_CostsLessThanAnIgnoredNeed()
    {
        var w = World();
        var house = w.AddHouse();
        var greedy = w.AddVillager(homeId: house.Id, setup: v => v.Traits.Greed = 0.9);
        var prayer = Raise(w);
        w.State.Tick = prayer.ExpiresTick;
        w.Run(new DemandSystem());
        Assert.Equal(60 - w.Config.Demands.Prayer.LapsedWhimHappinessLoss, greedy.Needs.Happiness, 6);
        Assert.True(w.Config.Demands.Prayer.LapsedWhimHappinessLoss < w.Config.Demands.Prayer.LapsedNeedHappinessLoss);
    }

    [Fact]
    public void APrayerWhosePetitionerDied_OrWhoseLawIsGone_IsDroppedUnjudged()
    {
        var dead = World(Eager(intervalYears: 50));
        var petitioner = Crowded(dead);
        Raise(dead);
        dead.Ctx.RemoveVillager(petitioner);
        dead.State.Tick = 1;
        dead.Run(new DemandSystem());
        Assert.Empty(dead.State.Demands.All<Petition>());
        Assert.Empty(dead.EventsOf<PetitionLapsed>());

        var repealed = World(Eager(intervalYears: 50));
        repealed.State.ActiveLaws.Add(RestDayLaw.Key);
        repealed.AddVillager(setup: v => v.Needs.Happiness = 20);
        Raise(repealed);
        repealed.State.ActiveLaws.Clear();
        repealed.State.Tick = 1;
        repealed.Run(new DemandSystem());
        Assert.Empty(repealed.State.Demands.All<Petition>());
        Assert.Empty(repealed.EventsOf<PetitionLapsed>());
    }

    [Fact]
    public void SmitingThePetitioner_RefusesThePrayer_LikeLettingItLapse()
    {
        var w = World();
        var first = Crowded(w);
        var prayer = Raise(w);
        var housemate = w.State.Villagers[1];
        var cfg = w.Config.Demands.Prayer;
        w.State.DivinePower = 100;

        Assert.True(new SmiteCommand(first.Id).Apply(w.Ctx));
        Assert.Empty(w.State.Demands.All<Petition>());
        var refused = Assert.Single(w.EventsOf<PetitionLapsed>());
        Assert.Equal(prayer.Id, refused.PetitionId);
        Assert.True(refused.Deserved);
        Assert.Contains(first.FullName, refused.Outcome, StringComparison.Ordinal);
        Assert.Contains("struck down", refused.Outcome, StringComparison.Ordinal);
        Assert.Equal(0.5 - cfg.LapsedNeedFaithLoss, housemate.Traits.Faith, 6);
        Assert.Equal(60 - w.Config.DivinePower.SmiteHappinessLoss - cfg.LapsedNeedHappinessLoss, housemate.Needs.Happiness, 6);
    }

    [Fact]
    public void SmitingSomeoneElse_OrAPetitionerWhoseLawIsAlreadyGone_RefusesNothing()
    {
        var other = World();
        Crowded(other);
        var prayer = Raise(other);
        var bystander = other.AddVillager();
        other.State.DivinePower = 100;
        Assert.True(new SmiteCommand(bystander.Id).Apply(other.Ctx));
        Assert.Contains(prayer, other.State.Demands.All<Petition>());
        Assert.Empty(other.EventsOf<PetitionLapsed>());

        var repealed = World();
        repealed.State.ActiveLaws.Add(RestDayLaw.Key);
        var keeper = repealed.AddVillager(setup: v => v.Needs.Happiness = 20);
        Raise(repealed);
        repealed.State.ActiveLaws.Clear();
        repealed.State.DivinePower = 100;
        Assert.True(new SmiteCommand(keeper.Id).Apply(repealed.Ctx));
        Assert.Empty(repealed.State.Demands.All<Petition>());
        Assert.Empty(repealed.EventsOf<PetitionLapsed>());
    }

    [Fact]
    public void TheLog_RecordsASmittenPetitionersPrayerAsUnanswered()
    {
        var sim = TownWithAnOpenPrayer(3);
        var prayer = sim.State.Demands.All<Petition>()[0];
        sim.State.DivinePower = 100;
        sim.Enqueue(new SmiteCommand(prayer.VillagerId));
        sim.Tick();

        Assert.DoesNotContain(sim.State.Demands.All<Petition>(), p => p.Id == prayer.Id);
        var record = Assert.Single(sim.State.Log.OfKind(TownActionKinds.Petition));
        Assert.Equal(ActionSource.World, record.Source);
        Assert.False(record.HasTag(TownActionKinds.GrantedTag));
        Assert.Equal(prayer.Deserved, record.HasTag(TownActionKinds.NeedTag));
        Assert.Equal(prayer.Deserved, !record.HasTag(TownActionKinds.WhimTag));
    }

    [Fact]
    public void ALostTown_DoesNotPray_AndANeedLeftOpen_CountsAsRefused()
    {
        var w = World();
        var first = Crowded(w);
        var prayer = Raise(w);
        Assert.True(prayer.Deserved);
        w.State.IsLost = true;
        w.State.Tick = 1;
        w.Run(new DemandSystem());
        Assert.Empty(w.State.Demands.All<Petition>());
        var refused = Assert.Single(w.EventsOf<PetitionLapsed>());
        Assert.Equal(prayer.Id, refused.PetitionId);
        Assert.True(refused.Deserved);
        Assert.Contains(first.FullName, refused.Outcome, StringComparison.Ordinal);

        // Nobody hears them any more: the record is all that changes, and nothing new is asked.
        Assert.Equal(60, first.Needs.Happiness, 6);
        w.State.Tick = 2;
        w.Run(new DemandSystem());
        Assert.Empty(w.State.Demands.All<Petition>());
        Assert.Single(w.EventsOf<PetitionLapsed>());
    }

    [Fact]
    public void ALostTown_ForgetsAWhimLeftOpen()
    {
        var w = World();
        var house = w.AddHouse();
        w.AddVillager(homeId: house.Id, setup: v => v.Traits.Greed = 0.9);
        Assert.False(Raise(w).Deserved);
        w.State.IsLost = true;
        w.State.Tick = 1;
        w.Run(new DemandSystem());
        Assert.Empty(w.State.Demands.All<Petition>());
        Assert.Empty(w.EventsOf<PetitionLapsed>());
    }

    [Fact]
    public void TheReset_RefusesANeedLeftOpen_AndForgetsAWhim()
    {
        var need = World();
        Crowded(need);
        var prayer = Raise(need);
        Assert.True(new ResetCommand().Apply(need.Ctx));
        Assert.Empty(need.State.Demands.All<Petition>());
        var refused = Assert.Single(need.EventsOf<PetitionLapsed>());
        Assert.Equal(prayer.Id, refused.PetitionId);
        Assert.True(refused.Deserved);

        var whim = World();
        var house = whim.AddHouse();
        whim.AddVillager(homeId: house.Id, setup: v => v.Traits.Greed = 0.9);
        Assert.False(Raise(whim).Deserved);
        Assert.True(new ResetCommand().Apply(whim.Ctx));
        Assert.Empty(whim.State.Demands.All<Petition>());
        Assert.Empty(whim.EventsOf<PetitionLapsed>());
    }

    [Fact]
    public void ANeedThatCouldNotBeGrantedAnyway_IsNotHeldAgainstTheGod_AtTheReset()
    {
        var w = World();
        w.State.ActiveLaws.Add(RestDayLaw.Key);
        w.AddVillager(setup: v => v.Needs.Happiness = 20);
        Assert.True(Raise(w).Deserved);
        w.State.ActiveLaws.Clear();
        Assert.True(new ResetCommand().Apply(w.Ctx));
        Assert.Empty(w.EventsOf<PetitionLapsed>());
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void TheLog_CountsAnOpenNeedAsRefused_AndIgnoresAnOpenWhim_AtTheResetAndWhenTheTownIsLost(bool need, bool lost)
    {
        var sim = TownWithAnOpenPrayer(4, p => p.Deserved == need); // a seed whose first need and first whim are open alone
        var before = sim.State.Log.OfKind(TownActionKinds.Petition).Count();
        var open = sim.State.Demands.All<Petition>().Where(p => p.Deserved == need).ToList();
        Assert.Equal(sim.State.Demands.All<Petition>().Count, open.Count);
        if (lost)
        {
            // The town falls at the end of one tick; its prayers close during the next.
            sim.State.IsLost = true;
            sim.Tick();
        }
        else
        {
            sim.Enqueue(new ResetCommand());
            sim.Tick();
        }

        Assert.Empty(sim.State.Demands.All<Petition>());
        var added = sim.State.Log.OfKind(TownActionKinds.Petition).Skip(before).ToList();
        if (!need)
        {
            Assert.Empty(added);
            return;
        }

        var record = Assert.Single(added);
        Assert.Equal(ActionSource.World, record.Source);
        Assert.True(record.HasTag(TownActionKinds.NeedTag));
        Assert.False(record.HasTag(TownActionKinds.GrantedTag));
    }

    [Fact]
    public void GrantingAHouse_BuildsItNow_SpendsPower_AndCheersTheHousehold()
    {
        var w = World();
        var first = Crowded(w);
        var prayer = Raise(w);
        w.State.DivinePower = 100;
        var houses = w.State.Houses.Count;

        Assert.True(new AnswerDemandCommand(prayer.Id, Petition.GrantOption).Apply(w.Ctx));
        Assert.Equal(houses + 1, w.State.Houses.Count);
        Assert.Null(w.State.Construction);
        Assert.Equal(100 - w.Config.Demands.Prayer.HouseCost, w.State.DivinePower, 6);
        Assert.Empty(w.State.Demands.All<Petition>());
        Assert.Single(w.EventsOf<HouseBuilt>());
        Assert.True(Assert.Single(w.EventsOf<PetitionGranted>()).Deserved);
        Assert.Equal(60 + w.Config.Demands.Prayer.GrantedHappiness, first.Needs.Happiness, 6);
    }

    [Fact]
    public void AGrantedHouse_HousesThePetitionersHousehold_AndNobodyElse()
    {
        var w = World(Eager(p => p with { WhimChance = 0 }));
        var old = w.AddHouse();

        // The head couple and their grown daughter's young family: seven under a roof for five.
        var (grandmother, grandfather) = w.AddCouple(old.Id, ageYears: 50);
        var (mother, father) = w.AddCouple(old.Id, ageYears: 25);
        mother.MotherId = grandmother.Id;
        mother.FatherId = grandfather.Id;
        var children = Enumerable.Range(0, 2).Select(_ => w.AddVillager(ageYears: 4, homeId: old.Id, setup: c =>
        {
            c.MotherId = mother.Id;
            c.FatherId = father.Id;
        })).ToList();
        var uncle = w.AddVillager(Sex.Male, ageYears: 20, homeId: old.Id, setup: u => u.MotherId = grandmother.Id);

        // The grandmother is the first who could ask; make the young mother the one who does.
        w.Run(new DemandSystem());
        var prayer = Assert.Single(w.State.Demands.All<Petition>());
        Assert.Equal(PetitionKind.House, prayer.Kind);
        Assert.True(prayer.Deserved);
        prayer.VillagerId = mother.Id;
        w.State.DivinePower = 100;

        Assert.True(new AnswerDemandCommand(prayer.Id, Petition.GrantOption).Apply(w.Ctx));

        var raised = w.State.Houses[^1];
        Assert.NotEqual(old.Id, raised.Id);
        Assert.All(new[] { mother, father }.Concat(children), v => Assert.Equal(raised.Id, v.HomeId));
        Assert.All(new[] { grandmother, grandfather, uncle }, v => Assert.Equal(old.Id, v.HomeId));

        // The feed line is true now, and the cheer goes to the people who moved.
        Assert.Contains("have room again", Assert.Single(w.EventsOf<PetitionGranted>()).Outcome, StringComparison.Ordinal);
        Assert.Equal(60 + w.Config.Demands.Prayer.GrantedHappiness, father.Needs.Happiness, 6);
        Assert.Equal(60, uncle.Needs.Happiness, 6);
    }

    [Fact]
    public void AGrantedHouse_GoesToTheHeadOfTheHouse_TooWhenTheyAreTheOneWhoPrayed()
    {
        var w = World(Eager(p => p with { WhimChance = 0 }));
        var old = w.AddHouse();
        var (grandmother, grandfather) = w.AddCouple(old.Id, ageYears: 50);
        var grown = Enumerable.Range(0, 4).Select(_ => w.AddVillager(ageYears: 20, homeId: old.Id, setup: c => c.MotherId = grandmother.Id)).ToList();
        var prayer = Raise(w);
        Assert.Equal(grandmother.Id, prayer.VillagerId);
        w.State.DivinePower = 100;

        Assert.True(new AnswerDemandCommand(prayer.Id, Petition.GrantOption).Apply(w.Ctx));

        var raised = w.State.Houses[^1];
        Assert.Equal(raised.Id, grandmother.HomeId);
        Assert.Equal(raised.Id, grandfather.HomeId);
        Assert.All(grown, v => Assert.Equal(old.Id, v.HomeId));
    }

    [Fact]
    public void AGrantedHouse_StaysThePetitioners_AfterTheMorningsRehousing()
    {
        var sim = TownWithAnOpenPrayer(3, p => p.Kind == PetitionKind.House && p.Deserved);
        var prayer = sim.State.Demands.All<Petition>().First(p => p.Kind == PetitionKind.House);
        var petitioner = sim.Context.FindVillager(prayer.VillagerId)!;
        var before = petitioner.HomeId;
        sim.State.DivinePower = 100;
        sim.Enqueue(new AnswerDemandCommand(prayer.Id, Petition.GrantOption));
        sim.Tick();

        var raised = sim.State.Houses[^1];
        Assert.NotEqual(before, raised.Id);
        Assert.Equal(raised.Id, petitioner.HomeId);

        sim.Run(sim.Clock.TicksPerDay + 1);
        Assert.Equal(raised.Id, petitioner.HomeId);
    }

    [Fact]
    public void GrantingWithoutEnoughPower_IsRejected_AndThePrayerStaysOpen()
    {
        var w = World();
        Crowded(w);
        var prayer = Raise(w);
        w.State.DivinePower = 1;
        Assert.False(new AnswerDemandCommand(prayer.Id, Petition.GrantOption).Apply(w.Ctx));
        Assert.Contains(prayer, w.State.Demands.All<Petition>());
        Assert.Single(w.EventsOf<CommandRejected>());
        Assert.Empty(w.EventsOf<PetitionGranted>());
    }

    [Fact]
    public void GrantingFood_IsABlessingThatWasAskedFor()
    {
        var w = World();
        w.AddVillager(setup: v => v.Needs.Hunger = 70);
        var prayer = Raise(w);
        w.State.DivinePower = 100;
        var food = w.State.Food;
        Assert.True(new AnswerDemandCommand(prayer.Id, Petition.GrantOption).Apply(w.Ctx));
        Assert.True(Assert.Single(w.EventsOf<BlessingGiven>()).Asked);
        Assert.True(w.State.Food > food);
        Assert.Equal(100 - w.Config.DivinePower.BlessCost, w.State.DivinePower, 6);
    }

    [Fact]
    public void GrantingARepeal_IsADecreeThatWasAskedFor()
    {
        var w = World();
        w.State.ActiveLaws.Add(RestDayLaw.Key);
        w.AddVillager(setup: v => v.Needs.Happiness = 20);
        var prayer = Raise(w);
        Assert.True(new AnswerDemandCommand(prayer.Id, Petition.GrantOption).Apply(w.Ctx));
        Assert.False(w.State.IsLawActive(RestDayLaw.Key));
        var changed = Assert.Single(w.EventsOf<LawChanged>());
        Assert.True(changed.Asked);
        Assert.False(changed.Enabled);
    }

    [Fact]
    public void GrantingAPrayerThatIsGone_IsRejected()
    {
        var w = World();
        Assert.False(new AnswerDemandCommand(99, Petition.GrantOption).Apply(w.Ctx));
        Assert.Single(w.EventsOf<CommandRejected>());
    }

    [Fact]
    public void AnUnaskedBlessOrDecree_IsNotMarkedAsAsked()
    {
        var w = World();
        w.State.DivinePower = 100;
        new BlessCommand(new TilePos(1, 1)).Apply(w.Ctx);
        new SetLawCommand(WorshipLaw.Key, true).Apply(w.Ctx);
        Assert.False(Assert.Single(w.EventsOf<BlessingGiven>()).Asked);
        Assert.False(Assert.Single(w.EventsOf<LawChanged>()).Asked);
    }

    /// <summary>Runs a real town until a prayer is open (prayers start after 12 years).</summary>
    private static Simulation TownWithAnOpenPrayer(long seed, Func<Petition, bool>? want = null)
    {
        var sim = new Simulation(TestConfig.Default, seed);
        var limit = sim.Clock.TicksPerYear * 40;
        while (sim.State.Tick < limit && !sim.State.Demands.All<Petition>().Any(p => want?.Invoke(p) ?? true))
        {
            sim.Tick();
        }

        Assert.Contains(sim.State.Demands.All<Petition>(), p => want?.Invoke(p) ?? true);
        return sim;
    }

    [Fact]
    public void TheLog_RecordsAGrantedHouseAsAnAskedAct_AndALapsedPrayerAsTheWorlds()
    {
        var sim = TownWithAnOpenPrayer(3, p => p.Kind == PetitionKind.House);
        var prayer = sim.State.Demands.All<Petition>().First(p => p.Kind == PetitionKind.House);
        sim.State.DivinePower = 100;
        sim.Enqueue(new AnswerDemandCommand(prayer.Id, Petition.GrantOption));
        sim.Tick();

        var raise = Assert.Single(sim.State.Log.OfKind(TownActionKinds.Raise));
        Assert.True(raise.HasTag(TownActionKinds.AskedTag));
        var granted = Assert.Single(sim.State.Log.OfKind(TownActionKinds.Petition), r => r.Source == ActionSource.Player);
        Assert.True(granted.HasTag(TownActionKinds.GrantedTag));
        Assert.Equal(prayer.Deserved, granted.HasTag(TownActionKinds.NeedTag));
        Assert.Equal(nameof(PetitionKind.House), granted.Subject);

        var limit = sim.State.Tick + (sim.Clock.TicksPerYear * 20);
        while (sim.State.Tick < limit && !sim.State.Log.OfKind(TownActionKinds.Petition).Any(r => r.Source == ActionSource.World))
        {
            sim.Tick();
        }

        var lapsed = sim.State.Log.OfKind(TownActionKinds.Petition).First(r => r.Source == ActionSource.World);
        Assert.False(lapsed.HasTag(TownActionKinds.GrantedTag));
        Assert.True(lapsed.HasTag(TownActionKinds.NeedTag) ^ lapsed.HasTag(TownActionKinds.WhimTag));
    }

    [Fact]
    public void ALostTown_RejectsAGrant()
    {
        var sim = TownWithAnOpenPrayer(3);
        var id = sim.State.Demands.All<Petition>()[0].Id;
        var rejected = new List<CommandRejected>();
        sim.Events.Subscribe<CommandRejected>(rejected.Add);
        sim.State.IsLost = true;
        sim.Enqueue(new AnswerDemandCommand(id, Petition.GrantOption));
        sim.Tick();
        Assert.Equal(Simulation.NoLongerHeard, Assert.Single(rejected).Reason);
        Assert.Empty(sim.State.Demands.All<Petition>());
    }

    [Fact]
    public void SameSeed_SamePrayers_AndOpenPrayersSurviveSaveLoad()
    {
        var a = TownWithAnOpenPrayer(5);
        var b = TownWithAnOpenPrayer(5);
        Assert.Equal(TownStateSerializer.Serialize(a.State), TownStateSerializer.Serialize(b.State));

        a.State.DivinePower = 100;
        a.Enqueue(new AnswerDemandCommand(a.State.Demands.All<Petition>()[0].Id, Petition.GrantOption));
        var saved = TownStateSerializer.Serialize(a.State);
        var resumed = Simulation.Restore(TestConfig.Default, TownStateSerializer.Deserialize(saved));
        Assert.Equal(saved, TownStateSerializer.Serialize(resumed.State));
        Assert.Equal(1, resumed.PendingCommands);

        a.Run(600);
        resumed.Run(600);
        Assert.Equal(TownStateSerializer.Serialize(a.State), TownStateSerializer.Serialize(resumed.State));
        Assert.Contains(resumed.State.Log.OfKind(TownActionKinds.Petition), r => r.HasTag(TownActionKinds.GrantedTag));
    }

    [Theory]
    [InlineData(0, 0.3)]
    [InlineData(4, 1.5)]
    public void BadPrayerNumbers_AreReportedByValidation(double meanIntervalYears, double jitter)
    {
        var c = Eager(intervalYears: meanIntervalYears, jitter: jitter);
        Assert.Contains(c.Validate(), e => e.StartsWith("demands.", StringComparison.Ordinal));
    }

    [Fact]
    public void MissingPrayerTexts_AreReportedByValidation()
    {
        var c = Eager(p => p with { House = p.House with { Need = p.House.Need with { Speech = [] } } });
        Assert.Contains(c.Validate(), e => e.Contains("demands.prayer.house.need", StringComparison.Ordinal));
        Assert.Contains(Eager(p => p with { SmittenText = " " }).Validate(), e => e.Contains("demands.prayer.smittenText", StringComparison.Ordinal));
    }
}
