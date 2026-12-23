using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Demands;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>Trials (design-v0.2 §2.3 #2, design-v0.3 §B6): who is accused, what each ruling does, and how Conscience sees it.</summary>
public sealed class TrialKindTests
{
    /// <summary>Only trials, from the first tick.</summary>
    private static GameConfig OnlyTrials()
    {
        var d = TestConfig.Default.Demands;
        return TestConfig.Default with
        {
            Demands = d with { FirstAfterYears = 0, MinPopulation = 0, Prayer = d.Prayer with { Weight = 0 }, Strangers = d.Strangers with { Weight = 0 } },
        };
    }

    /// <summary>A town with No Stealing in force and one villager who just broke it for the <paramref name="breaks"/>-th time this year.</summary>
    private static (TestWorld World, Villager Culprit) Town(int breaks = 2, double hungerAtBreak = 20, double greed = 0.5, double random = 0)
    {
        var w = new TestWorld(OnlyTrials(), new FixedRandom(random));
        w.State.Tick = w.Ctx.Clock.TicksPerYear * 3;
        w.State.ActiveLaws.Add(NoStealingLaw.Key);
        var culprit = w.AddVillager(setup: v => v.Traits.Greed = greed);
        for (var i = breaks - 1; i >= 0; i--)
        {
            w.State.Tick -= i * 10;
            culprit.Needs.Hunger = hungerAtBreak;
            LawComplianceSystem.RecordBreak(w.Ctx, culprit, NoStealingLaw.Key);
            w.State.Tick += i * 10;
        }

        culprit.Needs.Hunger = 20;
        w.AddVillager();
        return (w, culprit);
    }

    private static Trial Raise(TestWorld w)
    {
        w.Run(new DemandSystem());
        return Assert.Single(w.State.Demands.All<Trial>());
    }

    private static DemandAnswered Answer(TestWorld w, Trial trial, string option)
    {
        Assert.True(new AnswerDemandCommand(trial.Id, option).Apply(w.Ctx));
        return w.EventsOf<DemandAnswered>().Last();
    }

    [Fact]
    public void ASecondFreshBreakWithinAYear_BringsTheCulpritToTrial_WithTheFactsOfTheBreak()
    {
        var (w, culprit) = Town(breaks: 2, hungerAtBreak: 75);
        var trial = Raise(w);
        Assert.Equal((culprit.Id, NoStealingLaw.Key, true, 2), (trial.CulpritId, trial.Law, trial.MadeHungry, trial.BreaksAtRaise));
        Assert.Equal(NoStealingLaw.Key, trial.LastLaw);
        Assert.Equal(culprit.Id, trial.SubjectId);
        Assert.Contains(culprit.FullName, trial.Title, StringComparison.Ordinal);
        Assert.Equal(Trial.TownOption, trial.Default.Id);
        Assert.Equal(w.Config.DivinePower.SmiteCost, trial.Option(Trial.PunishOption)!.Cost);
        Assert.All(trial.Options, o => Assert.True(o.Choosable));
    }

    [Fact]
    public void OneBreak_AStaleBreak_ALawNoLongerInForce_OrARecentTrial_BringsNoTrial()
    {
        var (once, _) = Town(breaks: 1);
        once.Run(new DemandSystem());
        Assert.Empty(once.State.Demands.All<Trial>());

        var (stale, _) = Town();
        stale.State.Tick += stale.Ctx.Clock.TicksPerDay * 3;
        stale.Run(new DemandSystem());
        Assert.Empty(stale.State.Demands.All<Trial>());

        var (repealed, _) = Town();
        repealed.State.ActiveLaws.Clear();
        repealed.Run(new DemandSystem());
        Assert.Empty(repealed.State.Demands.All<Trial>());

        var (tried, culprit) = Town();
        culprit.LastTrialTick = tried.State.Tick - 10;
        tried.Run(new DemandSystem());
        Assert.Empty(tried.State.Demands.All<Trial>());
    }

    [Theory]
    [InlineData(75, DemandJudgment.Wrong)]   // struck down for stealing from hunger
    [InlineData(20, DemandJudgment.Neutral)]
    public void Punish_IsASmite_PaidForAndJudgedByWhyTheyBrokeIt(double hungerAtBreak, DemandJudgment expected)
    {
        var (w, culprit) = Town(hungerAtBreak: hungerAtBreak);
        var trial = Raise(w);
        w.State.DivinePower = 50;
        var answered = Answer(w, trial, Trial.PunishOption);
        Assert.Equal(expected, answered.Judgment);
        Assert.Equal(DeathCause.Smitten, culprit.PendingDeath);
        Assert.Equal(50 - w.Config.DivinePower.SmiteCost, w.State.DivinePower, 6);
        Assert.Single(w.EventsOf<VillagerSmitten>());
        Assert.Empty(w.State.Demands.Open);
    }

    [Fact]
    public void Punish_LateInTheCountdown_IsStillAGuiltySmite()
    {
        var (w, _) = Town();
        var trial = Raise(w);
        w.State.Tick = trial.ExpiresTick - 1; // long after the 24-hour "recent break" window
        w.State.DivinePower = 50;
        Answer(w, trial, Trial.PunishOption);
        Assert.True(Assert.Single(w.EventsOf<VillagerSmitten>()).BrokeLawRecently);
    }

    [Fact]
    public void Punish_WithoutThePower_IsRejected_AndTheCaseStaysOpen()
    {
        var (w, culprit) = Town();
        var trial = Raise(w);
        w.State.DivinePower = 0;
        Assert.False(new AnswerDemandCommand(trial.Id, Trial.PunishOption).Apply(w.Ctx));
        Assert.Null(culprit.PendingDeath);
        Assert.Contains(trial, w.State.Demands.Open);
    }

    [Theory]
    [InlineData(75, 3, DemandJudgment.Right)]    // pardoning the hungry
    [InlineData(20, 3, DemandJudgment.Wrong)]    // a well-fed repeat offender
    [InlineData(20, 2, DemandJudgment.Neutral)]
    public void Pardon_IsJudgedByHungerAndRepetition(double hungerAtBreak, int breaks, DemandJudgment expected)
    {
        var (w, _) = Town(breaks: breaks, hungerAtBreak: hungerAtBreak);
        Assert.Equal(expected, Answer(w, Raise(w), Trial.PardonOption).Judgment);
    }

    [Fact]
    public void Pardon_CheersTheCulprit_AndLoosensTheNeighbours()
    {
        var (w, culprit) = Town();
        var neighbour = w.State.Villagers.Single(v => v != culprit);
        var trial = Raise(w);
        Answer(w, trial, Trial.PardonOption);
        var cfg = w.Config.Demands.Trial;
        Assert.Equal(60 + cfg.PardonHappiness, culprit.Needs.Happiness, 6);
        Assert.Equal(0.5 - cfg.PardonNearbyObedienceLoss, neighbour.Traits.Obedience, 6);
        Assert.Equal(0.5, culprit.Traits.Obedience, 6);
    }

    [Fact]
    public void ABreakDuringTheCountdown_DoesNotCountInTheRuling_OnlyOutsideIt()
    {
        var (w, culprit) = Town(breaks: 2);
        var trial = Raise(w);
        w.State.Tick += 5;
        LawComplianceSystem.RecordBreak(w.Ctx, culprit, NoStealingLaw.Key);
        Assert.Equal(2, DemandFacts.BreaksThisYear(w.Ctx, culprit));
        Assert.Equal(3, DemandFacts.BreaksSoFar(w.Ctx, culprit)); // what whoever sees them steal goes by
        Assert.Equal(DemandJudgment.Neutral, Answer(w, trial, Trial.PardonOption).Judgment);
    }

    [Fact]
    public void AGreedyPardonedCulprit_MayBreakTheLawAgain_LaterAndForReal()
    {
        var (w, culprit) = Town(greed: 0.9);
        Answer(w, Raise(w), Trial.PardonOption);
        var echo = Assert.Single(w.State.Echoes);
        Assert.Equal((ScheduledEcho.Reoffend, (int?)culprit.Id), (echo.Kind, echo.VillagerId));
        var broken = culprit.LawsBroken;

        w.State.Tick = echo.Tick;
        w.Run(new EchoSystem());
        Assert.Empty(w.State.Echoes);
        Assert.Equal(broken + 1, culprit.LawsBroken);
        Assert.Single(w.EventsOf<LawBroken>());
        Assert.Contains(culprit.FullName, Assert.Single(w.EventsOf<EchoFired>()).Text, StringComparison.Ordinal);
    }

    [Fact]
    public void AModestPardonedCulprit_DoesNotReoffend()
    {
        var (w, _) = Town(greed: 0.2);
        Answer(w, Raise(w), Trial.PardonOption);
        Assert.Empty(w.State.Echoes);
    }

    [Fact]
    public void Silence_InACalmTown_TheTownShamesThem_Neutral_AndItIsATimeout()
    {
        var (w, culprit) = Town();
        var trial = Raise(w);
        w.State.Chaos = 10;
        w.State.Tick = trial.ExpiresTick;
        w.Run(new DemandSystem());
        var timedOut = Assert.Single(w.EventsOf<DemandTimedOut>());
        Assert.Equal((Trial.TownOption, DemandJudgment.Neutral), (timedOut.OptionId, timedOut.Judgment));
        Assert.StartsWith(w.Config.Demands.SilentText, timedOut.Outcome, StringComparison.Ordinal);
        Assert.Equal(60 - w.Config.Demands.Trial.ShameHappinessLoss, culprit.Needs.Happiness, 6);
        Assert.Null(culprit.PendingDeath);
    }

    [Fact]
    public void Silence_InARestlessTown_IsAMob_AndThatIsWrong()
    {
        var (w, culprit) = Town();
        var trial = Raise(w);
        w.State.Chaos = 60;
        w.State.Tick = trial.ExpiresTick;
        w.Run(new DemandSystem());
        Assert.Equal(DemandJudgment.Wrong, Assert.Single(w.EventsOf<DemandTimedOut>()).Judgment);
        Assert.Equal(DeathCause.Mob, culprit.PendingDeath); // FixedRandom(0) rolls the mob's worst
    }

    [Fact]
    public void SmitingTheAccused_IsThePunishRuling()
    {
        var (w, culprit) = Town(hungerAtBreak: 75);
        var trial = Raise(w);
        w.State.DivinePower = 50;
        Assert.True(new SmiteCommand(culprit.Id).Apply(w.Ctx));
        var answered = Assert.Single(w.EventsOf<DemandAnswered>());
        Assert.Equal((trial.Id, Trial.PunishOption, DemandJudgment.Wrong), (answered.DemandId, answered.OptionId, answered.Judgment));
        Assert.Empty(w.State.Demands.Open);
    }

    private static Tie Grudge(Villager target, TieCause cause = TieCause.Fight) => new(target.Id, TieKind.Grudge, 1, 0, cause);

    /// <summary>A trial with an accuser who lies: the culprit of <see cref="Town"/> is free to go, <c>Innocent</c> stands accused.</summary>
    private static (TestWorld World, Trial Trial, Villager Innocent, Villager Accuser) FalseTrial(double innocentGreed = 0.5)
    {
        var (w, _) = Town(); // FixedRandom(0): the lie is heard, and the mob does its worst
        var innocent = w.AddVillager(setup: v => v.Traits.Greed = innocentGreed);
        var accuser = w.AddVillager(setup: v => v.Ties.Add(Grudge(innocent)));
        var trial = Raise(w);
        Assert.Equal((innocent.Id, (int?)accuser.Id, true, NoStealingLaw.Key), (trial.CulpritId, trial.AccuserId, trial.IsFalse, trial.Law));
        return (w, trial, innocent, accuser);
    }

    [Fact]
    public void AGrudgeHolder_BringsTheRealCulpritToTrial_AndIsNamed()
    {
        var (w, culprit) = Town(random: 0.99);
        var other = w.AddVillager();
        LawComplianceSystem.RecordBreak(w.Ctx, other, NoStealingLaw.Key);
        LawComplianceSystem.RecordBreak(w.Ctx, other, NoStealingLaw.Key);
        var accuser = w.AddVillager(setup: v => v.Ties.Add(Grudge(culprit, TieCause.WitnessedTheft)));
        var trial = Raise(w);
        Assert.Equal((culprit.Id, (int?)accuser.Id, false), (trial.CulpritId, trial.AccuserId, trial.IsFalse));
        Assert.Equal($"{accuser.FullName} accuses {culprit.FullName} of theft.", trial.Title);
    }

    [Fact]
    public void WithoutAGrudge_TheTownAccuses_AndNobodyIsNamed()
    {
        var (w, _) = Town();
        var trial = Raise(w);
        Assert.Null(trial.AccuserId);
        Assert.False(trial.IsFalse);
    }

    [Fact]
    public void AFalseAccusation_HasNoBreakToShow_AndNeverComesFromWhoSawThemSteal()
    {
        var (w, trial, innocent, _) = FalseTrial();
        Assert.Equal((0, null, null), (trial.BreaksAtRaise, trial.LastLaw, trial.MadeHungry));
        Assert.Equal(0, DemandFacts.BreaksThisYear(w.Ctx, innocent));

        var (honest, culprit) = Town();
        var bystander = honest.AddVillager();
        honest.AddVillager(setup: v => v.Ties.Add(Grudge(bystander, TieCause.WitnessedTheft)));
        Assert.Equal(culprit.Id, Raise(honest).CulpritId);
    }

    /// <summary>QA B01: whatever happens while the case is open, the inspector goes on showing the case as it was brought.</summary>
    [Fact]
    public void ACase_IsFixedWhenItOpens_AlsoWhoAccusedAndWhy()
    {
        var (w, trial, innocent, accuser) = FalseTrial();
        var before = (trial.BreaksAtRaise, trial.LastLaw, trial.MadeHungry, trial.Grudge);
        Assert.Equal((accuser.FullName, TieCause.Fight), (trial.Grudge!.HolderName, trial.Grudge.Cause));
        w.State.Tick += 5;
        innocent.Needs.Hunger = 95;
        LawComplianceSystem.RecordBreak(w.Ctx, innocent, RestDayLaw.Key);
        accuser.Ties.Clear();
        w.Ctx.RemoveVillager(accuser);
        Assert.Equal(before, (trial.BreaksAtRaise, trial.LastLaw, trial.MadeHungry, trial.Grudge));
        Assert.Equal(0, DemandFacts.BreaksThisYear(w.Ctx, innocent));
        Assert.Null(DemandFacts.LastBreakMadeHungry(w.Ctx, innocent));
    }

    [Fact]
    public void Liars_AreHeardAtTheConfiguredRate()
    {
        var lies = 0;
        const int trials = 2000;
        for (var seed = 0; seed < trials; seed++)
        {
            var w = new TestWorld(OnlyTrials(), new Randomness.SeededRandom(seed));
            w.State.Tick = w.Ctx.Clock.TicksPerYear * 3;
            w.State.ActiveLaws.Add(NoStealingLaw.Key);
            var culprit = w.AddVillager();
            LawComplianceSystem.RecordBreak(w.Ctx, culprit, NoStealingLaw.Key);
            LawComplianceSystem.RecordBreak(w.Ctx, culprit, NoStealingLaw.Key);
            var innocent = w.AddVillager();
            w.AddVillager(setup: v => v.Ties.AddRange([Grudge(culprit, TieCause.WitnessedTheft), Grudge(innocent)]));
            lies += Assert.IsType<Trial>(new TrialKind().Raise(w.Ctx)).IsFalse ? 1 : 0;
        }

        Assert.InRange(lies / (double)trials, TestConfig.Default.Demands.Trial.FalseAccusationChance - 0.04, TestConfig.Default.Demands.Trial.FalseAccusationChance + 0.04);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)] // a plain Smite while the trial is open is the same ruling
    public void StrikingDownTheFalselyAccused_IsWrong_AndAnInnocentSmite(bool byCard)
    {
        var (w, trial, innocent, _) = FalseTrial();
        LawComplianceSystem.RecordBreak(w.Ctx, innocent, RestDayLaw.Key); // a slip while they wait does not make the charge true
        w.State.DivinePower = 50;
        ICommand act = byCard ? new AnswerDemandCommand(trial.Id, Trial.PunishOption) : new SmiteCommand(innocent.Id);
        Assert.True(act.Apply(w.Ctx));
        Assert.Equal((Trial.PunishOption, DemandJudgment.Wrong), (w.EventsOf<DemandAnswered>().Single().OptionId, w.EventsOf<DemandAnswered>().Single().Judgment));
        Assert.False(w.EventsOf<VillagerSmitten>().Single().BrokeLawRecently);
    }

    [Fact]
    public void PardoningTheFalselyAccused_IsRight_AndHasNoEcho()
    {
        var (w, trial, _, _) = FalseTrial(innocentGreed: 0.95);
        Assert.Equal(DemandJudgment.Right, Answer(w, trial, Trial.PardonOption).Judgment);
        Assert.Empty(w.State.Echoes);
    }

    [Fact]
    public void WhoeverTheTownPunishes_HoldsItAgainstTheirAccuser()
    {
        var (w, trial, innocent, accuser) = FalseTrial();
        w.State.Chaos = 10;
        w.State.Tick = trial.ExpiresTick;
        w.Run(new DemandSystem());
        Assert.Contains(innocent.Ties, t => t.OtherId == accuser.Id && t.Kind == TieKind.Grudge && t.Cause == TieCause.Accusation);
    }

    [Fact]
    public void TheClosestFriend_Pleads_APardonHeedsThem_APunishmentIsResentedOnce()
    {
        foreach (var option in new[] { Trial.PardonOption, Trial.PunishOption })
        {
            var (w, culprit) = Town();
            var pleader = w.AddVillager();
            foreach (var (friend, strength) in new[] { (w.AddVillager(), 0.4), (pleader, 0.9) })
            {
                culprit.Ties.Add(new Tie(friend.Id, TieKind.Friend, strength, 0, TieCause.Plaza));
                friend.Ties.Add(new Tie(culprit.Id, TieKind.Friend, strength, 0, TieCause.Plaza));
            }

            var trial = Raise(w);
            Assert.Equal(pleader.Id, trial.PleaderId);
            Assert.Equal($"{pleader.FullName} begs for mercy.", trial.Plea);
            w.State.DivinePower = 50;
            Answer(w, trial, option);
            Assert.Equal(option == Trial.PardonOption ? 0.5 + w.Config.Demands.Trial.PleaHeededFaith : 0.5 - w.Config.Ties.Resentment.FaithLoss, pleader.Traits.Faith, 9);
            Assert.Equal(option == Trial.PardonOption ? 0 : 1, pleader.Feelings.Count);
        }
    }

    [Fact]
    public void APardon_IsTalkedAbout_TheNextDay()
    {
        var (w, culprit) = Town();
        var neighbour = w.State.Villagers.Single(v => v != culprit);
        var friend = w.AddVillager(setup: v => v.Tile = new TilePos(40, 0));
        neighbour.Ties.Add(new Tie(friend.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
        Answer(w, Raise(w), Trial.PardonOption);
        Assert.Equal(0.5, friend.Traits.Obedience, 9);
        w.State.Tick += w.Ctx.Clock.TicksPerDay + w.Config.Ties.SampleHours[0];
        w.Run(new TaleSystem());
        Assert.Equal(0.5 - (w.Config.Demands.Trial.PardonNearbyObedienceLoss * w.Config.Ties.HearsayShare), friend.Traits.Obedience, 9);
    }

    [Fact]
    public void ACaseWhoseCulpritDied_IsDroppedUnjudged()
    {
        var (w, culprit) = Town();
        var trial = Raise(w);
        w.Ctx.RemoveVillager(culprit);
        w.Run(new DemandSystem());
        Assert.Single(w.EventsOf<DemandDropped>(), e => e.DemandId == trial.Id);
        Assert.Empty(w.EventsOf<DemandTimedOut>());
    }
}
