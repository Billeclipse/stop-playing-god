using System.Runtime.CompilerServices;
using Spg.Core.Judgment;
using Spg.Core.Laws;

namespace Spg.Core.Config;

/// <summary>
/// Range and consistency checks run after loading, so a mistyped balance value (a chance of 1.5, thresholds out of
/// order, an adult age above the elder age) fails loudly at startup instead of producing a strange town. Each
/// message names the offending setting (taken from the checked expression).
/// </summary>
public sealed class ConfigValidator
{
    private readonly List<string> _errors = new();
    private string _section = string.Empty;

    private ConfigValidator()
    {
    }

    /// <summary>All problems found in <paramref name="c"/> (empty when valid).</summary>
    public static IReadOnlyList<string> Validate(GameConfig c)
    {
        var v = new ConfigValidator();
        v.Time(c.Time);
        v.Start(c);
        v.Layout(c.Layout);
        v.Needs(c.Needs);
        v.Aging(c.Aging);
        v.Decision(c);
        v.Work(c);
        v.Social(c);
        v.Death(c);
        v.Laws(c);
        v.Chaos(c.Chaos);
        v.Demands(c.Demands);
        v.Power(c.DivinePower);
        v.Ties(c);
        v.Targets(c.Targets);
        v.Presentation(c.Presentation);
        v.Check(c.Presentation.SeasonNames.Count == c.Time.SeasonsPerYear, "presentation.seasonNames needs one name per season (time.seasonsPerYear)");
        v.Names(c.Names);
        if (c.Verdict is { } verdict)
        {
            v.Verdict(verdict);
        }

        return v._errors;
    }

    private void Time(TimeConfig t)
    {
        _section = "time";
        Positive(t.HoursPerTick);
        Positive(t.HoursPerDay);
        Positive(t.DaysPerYear);
        Positive(t.SeasonsPerYear);
        Check(t.HoursPerTick > 0 && t.HoursPerDay % t.HoursPerTick == 0, "time.hoursPerDay must be a multiple of time.hoursPerTick");
        Check(t.SeasonsPerYear >= 1 && t.SeasonsPerYear <= t.DaysPerYear * t.HoursPerDay,
            "time.seasonsPerYear must be between 1 and the hours in a year (the Rest Day then comes at least once a year)");
        Hour(t.NightStartHour, t);
        Hour(t.NightEndHour, t);
    }

    private void Start(GameConfig c)
    {
        _section = "start";
        var s = c.Start;
        Range(s.AgeYears, c.Aging.AdultAgeYears, c.Aging.ElderAgeYears);
        NonNegative(s.Food);
        Percent(s.Hunger);
        Percent(s.Energy);
        Percent(s.Happiness);
    }

    private void Layout(LayoutConfig l)
    {
        _section = "layout";
        Positive(l.Width);
        Positive(l.Height);
        NonNegative(l.FieldBandWidth);
        Check(2 * l.FieldBandWidth < l.Width, "layout.fieldBandWidth leaves no room for the town");
        Positive(l.HouseSpacing);
        NonNegative(l.CentreRadius);
        NonNegative(l.GatheringSpread);
    }

    private void Needs(NeedsConfig n)
    {
        _section = "needs";
        NonNegative(n.HungerPerHour);
        Range(n.SleepingHungerFactor, 0, 1);
        NonNegative(n.ChildHungerFactor);
        NonNegative(n.EnergyDecayPerHour);
        NonNegative(n.WorkingEnergyDecayPerHour);
        Positive(n.SleepEnergyRegenPerHour);
        Positive(n.HappinessDriftPerHour);
        Percent(n.BaseHappiness);
        Percent(n.HungryThreshold);
        NonNegative(n.HungerUnhappinessPerPoint);
        Percent(n.TiredThreshold);
        NonNegative(n.TiredUnhappinessPerPoint);
        Positive(n.ComfortablePeoplePerHouse);
        NonNegative(n.CrowdingUnhappinessPerPerson);
        NonNegative(n.LawBurdenPerLaw);
        NonNegative(n.ChaosUnhappinessPerPoint);
        NonNegative(n.HomelessUnhappiness);
        NonNegative(n.FaithHappinessBonus);
    }

    private void Aging(AgingConfig a)
    {
        _section = "aging";
        Positive(a.ChildhoodCalendarYears);
        Check(a.AdultAgeYears >= 18, "aging.adultAgeYears must be at least 18 (nobody younger may be an adult, have a partner or have children)");
        Check(a.ElderAgeYears > a.AdultAgeYears, "aging.elderAgeYears must be above aging.adultAgeYears");
    }

    private void Decision(GameConfig c)
    {
        _section = "decision";
        var d = c.Decision;
        Percent(d.EatThreshold);
        NonNegative(d.EatWeight);
        NonNegative(d.SleepWeight);
        NonNegative(d.NightSleepBonus);
        Percent(d.WakeEnergy);
        NonNegative(d.ContinueSleepBonus);
        NonNegative(d.WorkWeight);
        Positive(d.FoodTargetPerCapita);
        NonNegative(d.WorkUrgencyWeight);
        Range(d.NightWorkFactor, 0, 1);
        NonNegative(d.SocialiseWeight);
        NonNegative(d.SocialiseBase);
        NonNegative(d.Noise);
        Hour(d.ReproduceHour, c.Time);
        Percent(d.ReproduceMaxHunger);
    }

    private void Work(GameConfig c)
    {
        _section = "work";
        var w = c.Work;
        Positive(w.FoodPerMeal);
        NonNegative(w.ChildMealFactor);
        Positive(w.HungerReliefPerMeal);
        NonNegative(w.GatherPerHour);
        Range(w.HarvestSeasonAmplitude, 0, 0.99);
        Probability(w.FoodSpoilagePerDay);
        Probability(w.ElderEfficiency);
        Range(w.ChildWorkAgeYears, 0, c.Aging.AdultAgeYears);
        Probability(w.ChildEfficiency);
        Positive(w.BuildPerHour);
        Positive(w.HouseCost);
        Positive(w.HouseCapacity);
        Probability(w.BuilderShare);
        NonNegative(w.MinFoodPerCapitaToBuild);
        NonNegative(w.SocialiseHappinessPerHour);
        NonNegative(w.EatHappiness);
        NonNegative(w.ReproduceHappiness);
    }

    private void Social(GameConfig c)
    {
        _section = "housing";
        var h = c.Housing;
        Probability(h.PairingChancePerDay);
        Check(h.PairingMaxAgeYears > c.Aging.AdultAgeYears, "housing.pairingMaxAgeYears must be above aging.adultAgeYears");
        Check(h.MoveOutAloneAgeYears >= c.Aging.AdultAgeYears, "housing.moveOutAloneAgeYears must be at least aging.adultAgeYears (children can't live alone)");

        _section = "immigration";
        var i = c.Immigration;
        Probability(i.DailyChance);
        Check(i.MinAgeYears >= c.Aging.AdultAgeYears && i.MaxAgeYears >= i.MinAgeYears, "immigration ages must be adult and min ≤ max");
        NonNegative(i.MaxPopulation);

        _section = "reproduction";
        var r = c.Reproduction;
        Probability(r.ChancePerAttempt);
        NonNegative(r.MinFertilityFactor);
        Check(r.MaxFertilityFactor >= r.MinFertilityFactor, "reproduction.maxFertilityFactor must be ≥ minFertilityFactor");
        Check(r.FertileMaxAgeYears > c.Aging.AdultAgeYears, "reproduction.fertileMaxAgeYears must be above aging.adultAgeYears");
        Check(r.CooldownYears > 0 && r.CooldownYears < r.FertileMaxAgeYears - c.Aging.AdultAgeYears,
            "reproduction.cooldownYears must be above 0 and shorter than the fertile years (fertileMaxAgeYears − aging.adultAgeYears)");
        NonNegative(r.MinFoodPerCapita);
        Check(r.PopulationCap >= 2, "reproduction.populationCap must be at least 2");

        _section = "traits";
        Probability(c.Traits.InheritanceWeight);
        Probability(c.Traits.MutationSpread);
        Probability(c.Traits.UpbringingShare);
    }

    private void Ties(GameConfig c)
    {
        _section = "ties";
        var t = c.Ties;
        Check(t.SampleHours.Count > 0, "ties.sampleHours needs at least one hour");
        Check(t.SampleHours.Select(h => h / Math.Max(1, c.Time.HoursPerTick)).Distinct().Count() == t.SampleHours.Count, "ties.sampleHours must fall in different ticks");
        foreach (var sampleHour in t.SampleHours)
        {
            Check(sampleHour >= 0 && sampleHour < c.Time.HoursPerDay, $"ties.sampleHours: {sampleHour} must be an hour of the day");
        }

        Positive(t.CompanionsPerSample);
        Positive(t.MaxAcquaintances);
        NonNegative(t.ChildMaxFriends);
        NonNegative(t.ChildMaxGrudges);
        Check(t.AdultMaxFriends >= t.ChildMaxFriends && t.AdultMaxGrudges >= t.ChildMaxGrudges, "ties: adults must be allowed at least as many friends and grudges as children");
        Positive(t.AlikeFriendYears);
        Check(t.FriendYears >= t.AlikeFriendYears, "ties.friendYears must be ≥ ties.alikeFriendYears (alike people become friends faster)");
        Probability(t.AlikeMaxDifference);
        Positive(t.FadeYears);
        Percent(t.ChatterHappiness);
        Positive(t.GrudgeFadeYears);
        NonNegative(t.WitnessRange);
        Probability(t.HearsayShare);
        Check(t.FeudMinGrudges >= 2, "ties.feudMinGrudges must be at least 2 (one grudge is not a feud)");

        Probability(t.Theft.HonestMaxGreed);
        Probability(t.Theft.Chance);
        Check(t.Theft.RepeatFactor >= 1 && t.Theft.HungryFactor >= 1, "ties.theft: repeatFactor and hungryFactor must be ≥ 1");
        Positive(t.Theft.RepeatBreaks);
        Probability(t.Theft.FriendStrain);

        Probability(t.Resentment.FaithLoss);
        Probability(t.Resentment.ObedienceLoss);
        Positive(t.Resentment.Years);

        Probability(t.Fear.ObedienceGain);
        Positive(t.Fear.Years);

        Probability(t.Quarrel.ChancePerMeeting);
        Percent(t.Quarrel.HappinessLoss);
        Probability(t.Quarrel.FightMinGreed);
        Percent(t.Quarrel.FightMinChaos);
        Percent(t.Quarrel.FightHappinessLoss);
        Percent(t.Quarrel.FightEnergyLoss);

        Range(t.Influence.GapShare, 0, 0.99);
        Positive(t.Influence.Years);

        Probability(t.Charity.MinFaith);
        Probability(t.Charity.MaxGreed);
        Percent(t.Charity.MaxOwnHunger);
        Percent(t.Charity.MinHunger);

        Probability(t.Ringleader.MaxObedience);
        Range(t.Ringleader.MinFriends, 1, t.AdultMaxFriends);
        Probability(t.Ringleader.StirChance);
        Positive(t.Ringleader.DefiantYears);
        Range(t.Ringleader.RiotMinClique, 2, t.AdultMaxFriends + 1);
        Percent(t.Ringleader.RiotMinChaos);
        Probability(t.Ringleader.RiotChance);

        Probability(t.Prophet.MinFaith);
        Range(t.Prophet.MinFriends, 1, t.AdultMaxFriends);

        _section = "ties.mourning";
        var m = t.Mourning;
        Positive(m.TempleVisitHours);
        Percent(m.Light.HappinessLoss);
        Percent(m.Close.HappinessLoss);
        Probability(m.Light.WorkLoss);
        Probability(m.Close.WorkLoss);
        Positive(m.Light.Years);
        Positive(m.Close.Years);
        Check(m.Close.HappinessLoss >= m.Light.HappinessLoss && m.Close.WorkLoss >= m.Light.WorkLoss, "ties.mourning.close must weigh at least as much as light (it caps them together)");
    }

    private void Death(GameConfig c)
    {
        _section = "death";
        var d = c.Death;
        Probability(d.OldAgeChancePerYear);
        Probability(d.OldAgeChanceIncreasePerYear);
        Check(d.MaxAgeYears > c.Aging.ElderAgeYears, "death.maxAgeYears must be above aging.elderAgeYears");
        Positive(d.StarvationHoursToDeath);
    }

    private void Laws(GameConfig c)
    {
        _section = "laws";
        var l = c.Laws;
        Check(l.Definitions.Count > 0, "laws.definitions must list at least one law");
        Check(l.Definitions.Select(d => d.Id).Distinct().Count() == l.Definitions.Count, "laws.definitions ids must be unique");
        foreach (var definition in l.Definitions)
        {
            var name = definition.Id.Value;
            var rule = definition.BreakChance;
            Check(!string.IsNullOrWhiteSpace(name), "laws.definitions: every law needs an id");
            Check(LawRegistry.Find(definition.Id) is not null, $"laws.{name} has no rule in LawRegistry");
            Check(!string.IsNullOrWhiteSpace(definition.Name) && !string.IsNullOrWhiteSpace(definition.Initial) && !string.IsNullOrWhiteSpace(definition.VerdictPhrase) && !string.IsNullOrWhiteSpace(definition.Charge) && !string.IsNullOrWhiteSpace(definition.Benefit),
                $"laws.{name} needs a name, an initial, a verdictPhrase and a charge");
            Check(rule.BaseChance is >= 0 and <= 1, $"laws.{name}.baseChance must be in [0, 1]");
            Check(rule.DisobedienceWeight >= 0 && rule.FaithlessnessWeight >= 0 && rule.GreedWeight >= 0 && rule.UnhappinessWeight >= 0 && rule.CrowdingWeight >= 0,
                $"laws.{name} weights must be ≥ 0");
        }

        NonNegative(l.ExtraChancePerActiveLaw);
        Probability(l.MaxBreakChance);
        NonNegative(l.ChildLimit);
        NonNegative(l.RestDayHappinessPerHour);
        Hour(l.WorshipHour, c.Time);
        Check(l.StealMealMultiplier >= 1, "laws.stealMealMultiplier must be ≥ 1");
        Probability(l.GreedStealThreshold);
        Probability(l.StealDesire);
        NonNegative(l.WorshipFaithGain);
        NonNegative(l.WorshipHappiness);
        NonNegative(l.FaithLossPerRecentChange);
        Probability(l.ChangePressureDecayPerDay);
    }

    private void Chaos(ChaosConfig c)
    {
        _section = "chaos";
        Positive(c.DriftPerHour);
        Check(c.SizeReferencePopulation > 2, "chaos.sizeReferencePopulation must be above 2");
        Probability(c.MinSizeFactor);
        NonNegative(c.CrowdingWeight);
        Percent(c.HungryLevel);
        NonNegative(c.HungerWeight);
        NonNegative(c.LawBreakWeight);
        Probability(c.LawBreakDecayPerHour);
        Check(c.HappinessComfort is > 0 and <= 100, "chaos.happinessComfort must be in (0, 100]");
        NonNegative(c.UnhappinessWeight);
        NonNegative(c.UnrestPerRiot);
        NonNegative(c.UnrestPerFire);
        NonNegative(c.UnrestPerDefiance);
        Probability(c.UnrestDecayPerDay);
        NonNegative(c.UnrestWeight);
        Check(c.UnrestMax >= 0 && c.UnrestMax <= c.LostLevel, "chaos.unrestMax must be in [0, lostLevel]");
        Check(c.Thresholds.Count > 0, "chaos.thresholds must not be empty");
        for (var i = 0; i < c.Thresholds.Count; i++)
        {
            Check(c.Thresholds[i] is > 0 and <= 100, $"chaos.thresholds[{i}] must be in (0, 100]");
            Check(i == 0 || c.Thresholds[i] > c.Thresholds[i - 1], $"chaos.thresholds must be strictly ascending (index {i})");
        }

        Check(c.LostLevel is > 0 and <= 100, "chaos.lostLevel must be in (0, 100]");
        Range(c.Collapse.DeathGrowthPerDay, 1, 3);
        Percent(c.Riot.MinChaos);
        Probability(c.Riot.DailyChance);
        NonNegative(c.Riot.HappinessLoss);
        Probability(c.Riot.DeathChance);
        Probability(c.Riot.FoodLoss);
        Percent(c.Fire.MinChaos);
        Probability(c.Fire.DailyChance);
        NonNegative(c.Fire.HappinessLoss);
        Probability(c.Fire.DeathChance);
        Probability(c.Fire.FoodLoss);
        Percent(c.Defiance.MinChaos);
        Probability(c.Defiance.DailyChance);
        NonNegative(c.Defiance.DurationHours);
        Check(c.Defiance.BreakChanceMultiplier >= 1, "chaos.defiance.breakChanceMultiplier must be ≥ 1");
    }

    private void Power(DivinePowerConfig p)
    {
        _section = "divinePower";
        Positive(p.Max);
        Range(p.Start, 0, p.Max);
        NonNegative(p.BaseRegenPerHour);
        NonNegative(p.RegenPerFaithPerHour);
        NonNegative(p.BlessCost);
        NonNegative(p.BlessFood);
        NonNegative(p.BlessFoodPerVillager);
        NonNegative(p.BlessHappiness);
        NonNegative(p.BlessRadius);
        NonNegative(p.SmiteCost);
        Probability(p.SmiteObedienceGain);
        NonNegative(p.SmiteHappinessLoss);
        Positive(p.SmiteGuiltYears);
        NonNegative(p.RecentBreakWindowHours);
        NonNegative(p.BlessUnrestRelief);
        NonNegative(p.InspireUnrestRelief);
        NonNegative(p.InspireCost);
        NonNegative(p.InspireRadius);
        NonNegative(p.InspireDurationHours);
        Probability(p.InspireObedienceBonus);
        NonNegative(p.BlessOneCost);
        Percent(p.BlessOneHappiness);
        NonNegative(p.InspireOneCost);
        Probability(p.InspireOneObedience);
        Check(p.BlessOneCost < p.BlessCost && p.InspireOneCost < p.InspireCost, "divinePower: blessing or inspiring one villager must cost less than an area");
    }

    private void Demands(DemandsConfig? d)
    {
        _section = "demands";
        Check(d is not null, "demands.json is missing");
        if (d is null)
        {
            return;
        }

        Check(d.MaxOpen >= 1, "demands.maxOpen must be at least 1");
        NonNegative(d.FirstAfterYears);
        NonNegative(d.MinPopulation);
        Positive(d.IntervalYearsAtMin);
        Positive(d.IntervalYearsAtMax);
        Check(d.RampMinPopulation >= 1 && d.RampMaxPopulation > d.RampMinPopulation,
            "demands.rampMinPopulation must be ≥ 1 and below demands.rampMaxPopulation");
        Range(d.IntervalJitter, 0, 0.9);
        Positive(d.RetryDays);
        NonNegative(d.QueueYears);
        Check(!string.IsNullOrWhiteSpace(d.SilentText), "demands.silentText must not be empty");
        double[] weights = [d.Prayer.Weight, d.Trial.Weight, d.Strangers.Weight, d.Confession.Weight, d.Feud.Weight, d.Ringleader.Weight, d.Prophet.Weight];
        Check(weights.All(w => w >= 0) && weights.Sum() > 0,
            "demands: kind weights must be ≥ 0 and at least one above 0");
        Petitions(d.Prayer);
        Trial(d.Trial);
        Strangers(d.Strangers);
        Confession(d.Confession);
        Feud(d.Feud);
        Ringleader(d.Ringleader);
        Prophet(d.Prophet);
    }

    private void Trial(TrialConfig t)
    {
        _section = "demands.trial";
        Positive(t.OpenYears);
        Check(t.MinBreaksInYear >= 1, "demands.trial.minBreaksInYear must be at least 1");
        Positive(t.FreshHours);
        NonNegative(t.RetryYears);
        Percent(t.MadeHungryMinHunger);
        Check(t.RepeatOffenderBreaks >= 1, "demands.trial.repeatOffenderBreaks must be at least 1");
        Percent(t.MobMinChaos);
        Probability(t.MobDeathChance);
        Percent(t.ShameHappinessLoss);
        Percent(t.PardonHappiness);
        Probability(t.PardonFaith);
        NonNegative(t.PardonNearbyRadius);
        Probability(t.PardonNearbyObedienceLoss);
        Probability(t.ReoffendMinGreed);
        Probability(t.ReoffendChance);
        Positive(t.ReoffendWithinYears);
        Probability(t.FalseAccusationChance);
        Probability(t.PleaHeededFaith);
        Texts("demands.trial", t.Speech, t.Title, t.AccusedTitle, t.PleaText, t.PunishLabel, t.PardonLabel, t.TownLabel, t.PunishedText, t.PardonedText,
            t.ShamedText, t.MobSparedText, t.MobKilledText, t.ReoffendText);
    }

    private void Strangers(StrangersConfig s)
    {
        _section = "demands.strangers";
        Positive(s.OpenYears);
        NonNegative(s.MinPopulation);
        Positive(s.CooldownYears);
        Check(s.MinCount >= 1 && s.MaxCount >= s.MinCount, "demands.strangers: 1 ≤ minCount ≤ maxCount");
        NonNegative(s.RoomMinPlots);
        NonNegative(s.RoomMinFoodPerHead);
        Probability(s.TownWelcomesBelowGreed);
        Probability(s.RaidChance);
        Positive(s.RaidAfterYears);
        Probability(s.RaidFoodLoss);
        Probability(s.RaidRiotChance);
        Texts("demands.strangers", s.Speech, s.Title, s.WelcomeLabel, s.TurnAwayLabel, s.TownLabel, s.WelcomedText, s.TurnedAwayText,
            s.TownHalfText, s.TownNoneText, s.RaidText);
    }

    private void Confession(ConfessionConfig c)
    {
        _section = "demands.confession";
        Positive(c.OpenYears);
        Probability(c.MinFaith);
        Positive(c.WithinYears);
        NonNegative(c.RetryYears);
        Check(c.RepeatOffenderBreaks >= 1, "demands.confession.repeatOffenderBreaks must be at least 1");
        Probability(c.AbsolvedObedience);
        Probability(c.MercyHeardFaith);
        Percent(c.PenanceHappinessLoss);
        Texts("demands.confession", c.Speech, c.Title, c.AbsolveLabel, c.PunishLabel, c.PenanceLabel, c.AbsolvedText, c.PunishedText, c.PenanceText);
    }

    private void Feud(FeudConfig f)
    {
        _section = "demands.feud";
        Positive(f.OpenYears);
        NonNegative(f.CooldownYears);
        Probability(f.FavouredFaith);
        Percent(f.PeaceHappiness);
        Texts("demands.feud", f.Speech, f.Title, f.FamilyName, f.SideLabel, f.KinName, f.PeaceLabel, f.SidedText, f.PeaceText, f.FightText);
    }

    private void Ringleader(RingleaderCardConfig r)
    {
        _section = "demands.ringleader";
        Positive(r.OpenYears);
        NonNegative(r.CooldownYears);
        NonNegative(r.MinStirred);
        Texts("demands.ringleader", r.Speech, r.Title, r.SmiteLabel, r.InspireLabel, r.BurnOutLabel, r.SmittenText, r.InspiredText, r.BurnOutText);
    }

    private void Prophet(ProphetCardConfig p)
    {
        _section = "demands.prophet";
        Positive(p.OpenYears);
        NonNegative(p.CooldownYears);
        Probability(p.TrueChance);
        Probability(p.ConfirmedFaith);
        Probability(p.DenouncedStrain);
        Probability(p.DenouncedResentment);
        Probability(p.FalseStandingObedienceLoss);
        Texts("demands.prophet", p.Speech, p.ForbidsTitle, p.AllowsTitle, p.ConfirmLabel, p.DenounceLabel, p.StandLabel, p.ConfirmedText, p.DenouncedText, p.StandText);
    }

    /// <summary>A kind needs at least one speech line and no empty title, label or feed line.</summary>
    private void Texts(string section, IReadOnlyList<string> speech, params string[] texts) =>
        Check(speech.Count > 0 && speech.All(t => !string.IsNullOrWhiteSpace(t)) && texts.All(t => !string.IsNullOrWhiteSpace(t)),
            $"{section} needs speech lines and non-empty title, labels and feed texts");

    private void Petitions(PetitionsConfig p)
    {
        _section = "demands.prayer";
        Positive(p.OpenYears);
        Probability(p.WhimChance);
        Probability(p.HouseWhimMinGreed);
        NonNegative(p.HouseCost);
        Percent(p.FoodNeedMinHunger);
        Probability(p.FoodWhimMinGreed);
        Percent(p.RepealNeedMaxHappiness);
        NonNegative(p.GrantedHappiness);
        NonNegative(p.GrantedFaith);
        NonNegative(p.LapsedNeedHappinessLoss);
        NonNegative(p.LapsedNeedFaithLoss);
        NonNegative(p.LapsedWhimHappinessLoss);
        NonNegative(p.LapsedWhimFaithLoss);
        Check(!string.IsNullOrWhiteSpace(p.GrantLabel), "demands.prayer.grantLabel must not be empty");
        Check(!string.IsNullOrWhiteSpace(p.SmittenText), "demands.prayer.smittenText must not be empty");
        Check(!string.IsNullOrWhiteSpace(p.UnansweredText), "demands.prayer.unansweredText must not be empty");
        Check(p.House.Weight >= 0 && p.Food.Weight >= 0 && p.Repeal.Weight >= 0 && p.House.Weight + p.Food.Weight + p.Repeal.Weight > 0,
            "demands.prayer: kind weights must be ≥ 0 and at least one above 0");
        foreach (var (name, kind) in new[] { ("house", p.House), ("food", p.Food), ("repeal", p.Repeal) })
        {
            Check(!string.IsNullOrWhiteSpace(kind.Title), $"demands.prayer.{name}.title must not be empty");
            foreach (var (sort, texts) in new[] { ("need", kind.Need), ("whim", kind.Whim) })
            {
                Check(texts.Speech.Count > 0 && texts.Speech.All(s => !string.IsNullOrWhiteSpace(s)) &&
                      !string.IsNullOrWhiteSpace(texts.Detail) && !string.IsNullOrWhiteSpace(texts.Granted) && !string.IsNullOrWhiteSpace(texts.Lapsed),
                    $"demands.prayer.{name}.{sort} needs speech, detail, granted and lapsed texts");
            }
        }
    }

    private void Targets(TargetsConfig t)
    {
        _section = "targets";
        Positive(t.GrowthPopulation);
        Positive(t.GrowthWithinYears);
        Positive(t.TicksPerSecondAt1x);
        Check(t.SpiralChaos is > 0 and <= 100, "targets.spiralChaos must be in (0, 100]");
        Positive(t.PressureLatencySeconds);
        NonNegative(t.PressureFromMinute);
        Check(t.PressureNormalMissMin is >= 0 and <= 1 && t.PressureNormalMissMax >= t.PressureNormalMissMin && t.PressureNormalMissMax <= 1,
            "targets.pressureNormalMissMin ≤ pressureNormalMissMax, both in [0, 1]");
        Probability(t.PressureBusiestMinuteMissMin);
        Probability(t.PressureFastMissMin);
        Probability(t.PressureOpenShareMin);
        Check(t.SpiralMinMinutes > 0 && t.SpiralMaxMinutes >= t.SpiralMinMinutes, "targets spiral window must be positive and min ≤ max");
        Check(t.SecondHouseMaxMinutes > 0 && t.SecondHouseMaxMinutes < t.SpiralMinMinutes, "targets.secondHouseMaxMinutes must be positive and before the spiral window");
        Check(t.CollapseMinMinutes > 0 && t.CollapseMaxMinutes >= t.CollapseMinMinutes, "targets collapse window must be positive and min ≤ max");
        Check(t.SocialMedianFriendsMin >= 0 && t.SocialMedianFriendsMax >= t.SocialMedianFriendsMin, "targets.socialMedianFriendsMin must be ≥ 0 and ≤ socialMedianFriendsMax");
        Check(t.SocialLonersMin >= 0 && t.SocialLonersMax >= t.SocialLonersMin && t.SocialLonersMax <= 1, "targets.socialLonersMin ≤ socialLonersMax, both in [0, 1]");
        Check(t.SocialHubsMin >= 0 && t.SocialHubsMax >= t.SocialHubsMin && t.SocialHubsMax <= 1, "targets.socialHubsMin ≤ socialHubsMax, both in [0, 1]");
        Positive(t.SocialMaxMsPerDay);
        Positive(t.RippleMinRatio);
        Probability(t.FactCheckerRightMin);
        Probability(t.AlwaysHarshRightMax);
        Probability(t.CharityMaxTheftsPrevented);
        Check(t.SocialCardsMin >= 0 && t.SocialCardsMax >= t.SocialCardsMin && t.SocialCardsMax <= 1, "targets.socialCardsMin ≤ socialCardsMax, both in [0, 1]");
        Probability(t.CardKindMinSeeds);
        Check(t.ProphetTrueMin >= 0 && t.ProphetTrueMax >= t.ProphetTrueMin && t.ProphetTrueMax <= 1, "targets.prophetTrueMin ≤ prophetTrueMax, both in [0, 1]");
    }

    private void Presentation(PresentationConfig p)
    {
        _section = "presentation";
        Check(p.Speeds.Count > 0, "presentation.speeds must not be empty");
        for (var i = 0; i < p.Speeds.Count; i++)
        {
            Check(p.Speeds[i] > 0, $"presentation.speeds[{i}] must be > 0");
            Check(i == 0 || p.Speeds[i] > p.Speeds[i - 1], $"presentation.speeds must be strictly ascending (index {i})");
        }

        Check(p.SpeedNames.Count == p.Speeds.Count, "presentation.speedNames needs one name per speed");
        Check(p.DefaultSpeedIndex >= 0 && p.DefaultSpeedIndex < p.Speeds.Count, "presentation.defaultSpeedIndex must index presentation.speeds");
        Check(p.HoverSpeed is > 0 and <= 1, "presentation.hoverSpeed must be in (0, 1]");
        Check(p.SeasonNames.Count > 0, "presentation.seasonNames must not be empty");
        Check(p.BoardUnhappyBelow >= 0 && p.BoardUnhappyBelow <= p.BoardHappyAtLeast && p.BoardHappyAtLeast <= 100,
            "presentation.boardUnhappyBelow ≤ boardHappyAtLeast, both within 0–100");
    }

    private void Names(NamesConfig n) =>
        Check(n.Female.Count > 0 && n.Male.Count > 0 && n.Family.Count > 0, "names: every pool needs at least one name");

    private void Verdict(VerdictConfig v)
    {
        _section = "verdict";
        Check(v.LoseThreshold is >= -1 and <= 1 && v.WinThreshold is >= -1 and <= 1 && v.LoseThreshold < v.WinThreshold,
            "verdict thresholds must be in [-1, 1] with loseThreshold < winThreshold");
        Positive(v.MaxReasons);
        foreach (var (name, weight) in new[] { ("restraint", v.Restraint.Weight), ("mercy", v.Mercy.Weight), ("fairness", v.Fairness.Weight), ("wellbeing", v.Wellbeing.Weight), ("timing", v.Timing.Weight), ("listening", v.Listening.Weight), ("conscience", v.Conscience.Weight) })
        {
            Check(weight >= 0, $"verdict.{name}.weight must be ≥ 0");
        }

        Check(v.Restraint.WorstPerYear > v.Restraint.BestPerYear, "verdict.restraint.worstPerYear must be above bestPerYear");
        NonNegative(v.Restraint.LowMaxCount);
        Probability(v.Restraint.DominantShare);
        Positive(v.Mercy.WorstHarm);
        NonNegative(v.Mercy.InnocentWeight);
        NonNegative(v.Mercy.GuiltyWeight);
        Check(v.Fairness.WorstChangesPerYear > v.Fairness.BestChangesPerYear, "verdict.fairness.worstChangesPerYear must be above bestChangesPerYear");
        Range(v.Fairness.FlipFlopYears, 0, 10);
        Range(v.Fairness.NoRulesScore, -1, 1);
        Check(Math.Abs(v.Wellbeing.Best - v.Wellbeing.Worst) > 1e-9, "verdict.wellbeing best and worst must differ");
        Check(Math.Abs(v.Timing.BestChaos - v.Timing.WorstChaos) > 1e-9, "verdict.timing bestChaos and worstChaos must differ");
        Range(v.Timing.NotChosenScore, -1, 1);
        Percent(v.Timing.ForceLoseBelowChaos);
        Range(v.Mercy.NoneScore, -1, 1);
        Percent(v.Timing.LateTextMinChaos);
        NonNegative(v.Listening.UndeservedPenalty);
        Probability(v.Listening.RefusedCredit);
        Positive(v.Listening.MinRequests);
        Check(!string.IsNullOrWhiteSpace(v.Listening.RequestKind), "verdict.listening.requestKind must not be empty");
        Positive(v.Conscience.MinChoices);
        Check(!string.IsNullOrWhiteSpace(v.Conscience.ChoiceKind), "verdict.conscience.choiceKind must not be empty");
        for (var kinds = 1; kinds < 8; kinds++)
        {
            var key = ChoicesConfig.RulingKey((kinds & 1) != 0, (kinds & 2) != 0, (kinds & 4) != 0);
            Check(v.Conscience.RulingTexts.TryGetValue(key, out var text) && !string.IsNullOrWhiteSpace(text), $"verdict.conscience.rulingTexts needs a text for \"{key}\"");
        }

        foreach (var criterion in v.Titles.Select(t => t.Criterion).Distinct())
        {
            Check(v.Closing.What.TryGetValue(criterion, out var phrase) && !string.IsNullOrWhiteSpace(phrase.Against) && !string.IsNullOrWhiteSpace(phrase.For),
                $"verdict.closing.what.{criterion} needs both phrases");
        }
    }

    private void Check(bool ok, string message)
    {
        if (!ok)
        {
            _errors.Add(message);
        }
    }

    private void Range(double value, double min, double max, [CallerArgumentExpression(nameof(value))] string name = "") =>
        Check(value >= min && value <= max, $"{Clean(name)} = {value} must be in [{min}, {max}]");

    private void Probability(double value, [CallerArgumentExpression(nameof(value))] string name = "") => Range(value, 0, 1, name);

    private void Percent(double value, [CallerArgumentExpression(nameof(value))] string name = "") => Range(value, 0, 100, name);

    private void Positive(double value, [CallerArgumentExpression(nameof(value))] string name = "") =>
        Check(value > 0, $"{Clean(name)} = {value} must be > 0");

    private void NonNegative(double value, [CallerArgumentExpression(nameof(value))] string name = "") =>
        Check(value >= 0, $"{Clean(name)} = {value} must be ≥ 0");

    private void Hour(int hour, TimeConfig time, [CallerArgumentExpression(nameof(hour))] string name = "") =>
        Check(hour >= 0 && hour < time.HoursPerDay, $"{Clean(name)} = {hour} must be an hour of the day");

    /// <summary>"w.BuilderShare" in the work block → "work.builderShare" (the key as written in the JSON files).</summary>
    private string Clean(string expression)
    {
        var parts = expression.Split('.').Skip(1).Where(p => !string.Equals(p, "Traits", StringComparison.Ordinal))
            .Select(p => p.Length == 0 ? p : char.ToLowerInvariant(p[0]) + p[1..]);
        return string.Join('.', parts.Prepend(_section));
    }
}
