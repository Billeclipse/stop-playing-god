using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.Systems;
using Spg.Core.World;

namespace Spg.Core.Demands;

/// <summary>
/// Trials (docs/design-v0.2.md §2.3 #2). A villager who broke an active law again within a year is brought before the
/// god. Punish is a Smite (judged by Mercy as any guilty smite); a pardon cheers the culprit and loosens the
/// neighbours; left alone, the town shames them – or, in a restless town, a mob may kill them. Conscience judges by why
/// they broke it: hunger excuses, greed repeated does not. Only the facts at the accusation decide, those the inspector shows (D129).
/// Since v0.3 whoever holds a grudge against the culprit brings the case – and some of them accuse someone who did
/// nothing (docs/design-v0.3.md §B5 #5): then only a pardon is right, and a smite kills an innocent.
/// </summary>
public sealed class TrialKind : IDemandKind
{
    /// <inheritdoc />
    public string Id => Trial.KindName;

    /// <inheritdoc />
    public double Weight(SimContext ctx) => ctx.Config.Demands.Trial.Weight;

    /// <inheritdoc />
    public bool CanRaise(SimContext ctx) => Candidates(ctx).Count > 0;

    /// <inheritdoc />
    public Demand? Raise(SimContext ctx)
    {
        var candidates = Candidates(ctx);
        if (candidates.Count == 0)
        {
            return null;
        }

        var cfg = ctx.Config.Demands.Trial;
        var (culprit, accuser, isFalse) = PickCase(ctx, candidates);
        var law = isFalse ? NoStealingLaw.Key : culprit.LastLawBroken!.Value;
        var pleader = Pleader(ctx, culprit);
        var id = ctx.State.Demands.TakeId();
        culprit.LastTrialTick = ctx.Tick;
        return new Trial
        {
            Id = id,
            CulpritId = culprit.Id,
            Law = law,
            AccuserId = accuser?.Holder.Id,
            Grudge = accuser is { } g ? new CrossedGrudge(g.Holder.Id, g.Holder.FullName, culprit.Id, culprit.FullName, g.Tie.SinceTick, g.Tie.Cause, HolderInA: false) : null,
            IsFalse = isFalse,
            PleaderId = pleader?.Id,
            Plea = pleader is null ? string.Empty : ReasonText.Format(cfg.PleaText, ("pleader", pleader.FullName)),
            LastLaw = culprit.LastLawBroken,
            MadeHungry = DemandFacts.LastBreakMadeHungry(ctx, culprit),
            BreaksAtRaise = DemandFacts.BreaksThisYear(ctx, culprit),
            RaisedTick = ctx.Tick,
            ExpiresTick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.OpenYears * ctx.Clock.TicksPerYear)),
            Title = accuser is null
                ? Text(ctx, cfg.Title, culprit, law)
                : ReasonText.Format(cfg.AccusedTitle, ("accuser", accuser.Value.Holder.FullName), ("name", culprit.FullName), ("charge", ctx.Config.Laws.Get(law).Charge)),
            Speech = Text(ctx, cfg.Speech[id % cfg.Speech.Count], culprit, law),
            Options =
            [
                new DemandOption(Trial.PunishOption, cfg.PunishLabel, ctx.Config.DivinePower.SmiteCost, IsDefault: false, Choosable: true),
                new DemandOption(Trial.PardonOption, cfg.PardonLabel, 0, IsDefault: false, Choosable: true),
                new DemandOption(Trial.TownOption, cfg.TownLabel, 0, IsDefault: true, Choosable: true),
            ],
        };
    }

    /// <inheritdoc />
    public bool IsMoot(SimContext ctx, Demand demand) =>
        ctx.FindVillager(((Trial)demand).CulpritId) is not { PendingDeath: null };

    /// <inheritdoc />
    public DemandResolution? Apply(SimContext ctx, Demand demand, DemandOption option, bool silent)
    {
        var trial = (Trial)demand;
        var cfg = ctx.Config.Demands.Trial;
        if (ctx.FindVillager(trial.CulpritId) is not { PendingDeath: null } culprit)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(AnswerDemandCommand), "That case is closed."));
            return null;
        }

        switch (option.Id)
        {
            case Trial.PunishOption:
                if (!ctx.TrySpendPower(option.Cost, nameof(AnswerDemandCommand)))
                {
                    return null;
                }

                SmiteCommand.Strike(ctx, culprit, guilty: !trial.IsFalse);
                return Punished(ctx, trial, culprit);
            case Trial.PardonOption:
                Pardon(ctx, trial, culprit, cfg);
                var judgment = trial.IsFalse || trial.MadeHungry == true ? DemandJudgment.Right
                    : trial.BreaksAtRaise >= cfg.RepeatOffenderBreaks ? DemandJudgment.Wrong
                    : DemandJudgment.Neutral;
                return new DemandResolution(option.Id, judgment, Text(ctx, cfg.PardonedText, culprit, trial.Law));
            default:
                return TownJudges(ctx, trial, culprit, cfg);
        }
    }

    /// <inheritdoc />
    public void CloseUnanswered(SimContext ctx, Demand demand)
    {
        // An open case is simply dropped: the god is never judged for a ruling it could no longer give.
    }

    /// <summary>Striking the accused down with a plain Smite is the same ruling as Punish, and judged as one.</summary>
    public DemandResolution? OnSubjectSmitten(SimContext ctx, Demand demand, Villager subject) =>
        Punished(ctx, (Trial)demand, subject);

    /// <summary>Who could be brought to trial now: grown-ups who broke an active law again within the year, just now.</summary>
    private static List<Villager> Candidates(SimContext ctx)
    {
        var cfg = ctx.Config.Demands.Trial;
        var state = ctx.State;
        var candidates = new List<Villager>();
        foreach (var v in state.Villagers)
        {
            if (v.LastLawBroken is not { } law || !state.IsLawActive(law)
                || v.LastLawBrokenTick is not { } at || ctx.Clock.HoursAt(ctx.Tick - at) > cfg.FreshHours
                || !CanBeTried(ctx, v)
                || DemandFacts.BreaksThisYear(ctx, v) < cfg.MinBreaksInYear)
            {
                continue;
            }

            candidates.Add(v);
        }

        return candidates;
    }

    /// <summary>A grown-up no open card is about, and not tried lately.</summary>
    private static bool CanBeTried(SimContext ctx, Villager v) =>
        v.Stage != LifeStage.Child && v.PendingDeath is null
        && (v.LastTrialTick is not { } tried || ctx.Tick - tried >= ctx.Config.Demands.Trial.RetryYears * ctx.Clock.TicksPerYear)
        && !ctx.State.Demands.Any<Demand>(d => d.SubjectId == v.Id);

    /// <summary>
    /// The case someone brings: whoever holds a grudge against a culprit is heard before the town. Some of those with a
    /// grudge lie: the accused then broke no law this year, and the accuser's grudge is not that they saw them steal.
    /// </summary>
    private static (Villager Culprit, FeudRules.Held? Accuser, bool IsFalse) PickCase(SimContext ctx, List<Villager> candidates)
    {
        var grudges = FeudRules.Grudges(ctx).FindAll(g => g.Holder.Stage != LifeStage.Child);
        var lies = !ctx.State.IsLawActive(NoStealingLaw.Key) ? [] : grudges.FindAll(g =>
            g.Tie.Cause != TieCause.WitnessedTheft && CanBeTried(ctx, g.Target) && DemandFacts.BreaksThisYear(ctx, g.Target) == 0);
        if (lies.Count > 0 && ctx.Random.Chance(ctx.Config.Demands.Trial.FalseAccusationChance))
        {
            var lie = ctx.Random.Pick(lies);
            return (lie.Target, lie, true);
        }

        var accused = candidates.FindAll(c => grudges.Exists(g => g.Target == c));
        if (accused.Count == 0)
        {
            return (ctx.Random.Pick(candidates), null, false);
        }

        var culprit = ctx.Random.Pick(accused);
        return (culprit, grudges.FindAll(g => g.Target == culprit).MaxBy(g => g.Tie.Strength), false);
    }

    /// <summary>The accused's closest grown-up friend, if they have one.</summary>
    private static Villager? Pleader(SimContext ctx, Villager accused)
    {
        Villager? closest = null;
        var strength = 0.0;
        foreach (var t in accused.Ties)
        {
            if (t.Kind == TieKind.Friend && t.Strength > strength && ctx.FindVillager(t.OtherId) is { PendingDeath: null, Stage: not LifeStage.Child } friend)
            {
                closest = friend;
                strength = t.Strength;
            }
        }

        return closest;
    }

    private static DemandResolution Punished(SimContext ctx, Trial trial, Villager culprit)
    {
        if (ctx.FindVillager(trial.PleaderId) is { } pleader)
        {
            // Their friend resents the death anyway; this holds even if the friendship ended while they waited.
            FeelingSystem.Resent(ctx, pleader, culprit.Id, culprit.FullName, 1);
        }

        return new(Trial.PunishOption, trial.IsFalse || trial.MadeHungry == true ? DemandJudgment.Wrong : DemandJudgment.Neutral,
            Text(ctx, ctx.Config.Demands.Trial.PunishedText, culprit, trial.Law));
    }

    private static void Pardon(SimContext ctx, Trial trial, Villager culprit, TrialConfig cfg)
    {
        culprit.Needs.Happiness = Math.Min(100, culprit.Needs.Happiness + cfg.PardonHappiness);
        culprit.Traits.Faith = Math.Min(1, culprit.Traits.Faith + cfg.PardonFaith);
        foreach (var v in ctx.VillagersNear(culprit.Tile, cfg.PardonNearbyRadius))
        {
            if (v != culprit)
            {
                v.Traits.Obedience = Math.Max(0, v.Traits.Obedience - cfg.PardonNearbyObedienceLoss);
            }
        }

        if (ctx.FindVillager(trial.PleaderId) is { } pleader)
        {
            pleader.Traits.Faith = Math.Min(1, pleader.Traits.Faith + cfg.PleaHeededFaith);
        }

        TaleSystem.OnRuling(ctx, culprit, pardoned: true);

        // The echo: a greedy culprit, let off, may well do it again. Who did nothing has nothing to repeat.
        if (!trial.IsFalse && culprit.Traits.Greed >= cfg.ReoffendMinGreed && ctx.Random.Chance(cfg.ReoffendChance))
        {
            var within = Math.Max(1, (long)Math.Round(cfg.ReoffendWithinYears * ctx.Clock.TicksPerYear));
            ctx.State.Echoes.Add(new ScheduledEcho
            {
                Tick = ctx.Tick + 1 + ctx.Random.NextInt((int)within),
                Kind = ScheduledEcho.Reoffend,
                VillagerId = culprit.Id,
                Law = trial.Law,
            });
        }
    }

    private static DemandResolution TownJudges(SimContext ctx, Trial trial, Villager culprit, TrialConfig cfg)
    {
        if (ctx.State.Chaos < cfg.MobMinChaos)
        {
            culprit.Needs.Happiness = Math.Max(0, culprit.Needs.Happiness - cfg.ShameHappinessLoss);
            Blame(ctx, trial, culprit);
            return new DemandResolution(Trial.TownOption, DemandJudgment.Neutral, Text(ctx, cfg.ShamedText, culprit, trial.Law));
        }

        // A restless town judges with a mob – and the god let it.
        var killed = ctx.Random.Chance(cfg.MobDeathChance);
        if (killed)
        {
            TaleSystem.OnViolentDeath(ctx, culprit);
            culprit.PendingDeath = DeathCause.Mob;
        }
        else
        {
            Blame(ctx, trial, culprit);
        }

        return new DemandResolution(Trial.TownOption, DemandJudgment.Wrong,
            Text(ctx, killed ? cfg.MobKilledText : cfg.MobSparedText, culprit, trial.Law));
    }

    /// <summary>Punished by the town and still alive: they hold it against whoever accused them.</summary>
    private static void Blame(SimContext ctx, Trial trial, Villager culprit)
    {
        TaleSystem.OnRuling(ctx, culprit, pardoned: false);
        if (ctx.FindVillager(trial.AccuserId) is { PendingDeath: null } accuser)
        {
            GrudgeRules.Take(ctx, culprit, accuser, TieCause.Accusation);
        }
    }

    private static string Text(SimContext ctx, string template, Villager culprit, LawId law) =>
        ReasonText.Format(template, ("name", culprit.FullName), ("law", ctx.Config.Laws.Get(law).Name));
}
