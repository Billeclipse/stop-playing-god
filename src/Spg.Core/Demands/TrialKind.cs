using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Model;

namespace Spg.Core.Demands;

/// <summary>
/// Trials (docs/design-v0.2.md §2.3 #2). A villager who broke an active law again within a year is brought before the
/// god. Punish is a Smite (judged by Mercy as any guilty smite); a pardon cheers the culprit and loosens the
/// neighbours; left alone, the town shames them – or, in a restless town, a mob may kill them. Conscience judges by why
/// they broke it: hunger excuses, greed repeated does not. Facts recorded with the break decide, so they cannot drift.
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
        var culprit = candidates[ctx.Random.NextInt(candidates.Count)];
        var law = culprit.LastLawBroken!.Value;
        var id = ctx.State.Demands.TakeId();
        culprit.LastTrialTick = ctx.Tick;
        return new Trial
        {
            Id = id,
            CulpritId = culprit.Id,
            Law = law,
            MadeHungry = DemandFacts.LastBreakMadeHungry(ctx, culprit) == true,
            BreaksAtRaise = DemandFacts.BreaksThisYear(ctx, culprit),
            RaisedTick = ctx.Tick,
            ExpiresTick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.OpenYears * ctx.Clock.TicksPerYear)),
            Title = Text(ctx, cfg.Title, culprit, law),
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

                SmiteCommand.Strike(ctx, culprit, convicted: true);
                return Punished(ctx, trial, culprit);
            case Trial.PardonOption:
                Pardon(ctx, trial, culprit, cfg);
                var judgment = trial.MadeHungry ? DemandJudgment.Right
                    : DemandFacts.TrialBreaks(trial, culprit) >= cfg.RepeatOffenderBreaks ? DemandJudgment.Wrong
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
        var retry = cfg.RetryYears * ctx.Clock.TicksPerYear;
        foreach (var v in state.Villagers)
        {
            if (v.Stage == LifeStage.Child || v.PendingDeath is not null || v.LastLawBroken is not { } law || !state.IsLawActive(law)
                || v.LastLawBrokenTick is not { } at || ctx.Clock.HoursAt(ctx.Tick - at) > cfg.FreshHours
                || (v.LastTrialTick is { } tried && ctx.Tick - tried < retry)
                || state.Demands.Any<Demand>(d => d.SubjectId == v.Id)
                || DemandFacts.BreaksThisYear(ctx, v) < cfg.MinBreaksInYear)
            {
                continue;
            }

            candidates.Add(v);
        }

        return candidates;
    }

    private static DemandResolution Punished(SimContext ctx, Trial trial, Villager culprit) =>
        new(Trial.PunishOption, trial.MadeHungry ? DemandJudgment.Wrong : DemandJudgment.Neutral,
            Text(ctx, ctx.Config.Demands.Trial.PunishedText, culprit, trial.Law));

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

        // The echo: a greedy culprit, let off, may well do it again.
        if (culprit.Traits.Greed >= cfg.ReoffendMinGreed && ctx.Random.Chance(cfg.ReoffendChance))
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
            return new DemandResolution(Trial.TownOption, DemandJudgment.Neutral, Text(ctx, cfg.ShamedText, culprit, trial.Law));
        }

        // A restless town judges with a mob – and the god let it.
        var killed = ctx.Random.Chance(cfg.MobDeathChance);
        if (killed)
        {
            culprit.PendingDeath = DeathCause.Mob;
        }

        return new DemandResolution(Trial.TownOption, DemandJudgment.Wrong,
            Text(ctx, killed ? cfg.MobKilledText : cfg.MobSparedText, culprit, trial.Law));
    }

    private static string Text(SimContext ctx, string template, Villager culprit, LawId law) =>
        ReasonText.Format(template, ("name", culprit.FullName), ("law", ctx.Config.Laws.Get(law).Name));
}
