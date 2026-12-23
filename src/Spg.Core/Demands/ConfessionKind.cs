using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.Systems;

namespace Spg.Core.Demands;

/// <summary>
/// Confessions (docs/design-v0.3.md §B6). A faithful thief whose friend saw the theft comes to the god. Absolved, they obey
/// better and their friends hear of the mercy; punished, they die by a Smite; left alone, the town sets a penance.
/// Conscience judges by hunger and by how often they broke the law – both fixed when they came.
/// </summary>
public sealed class ConfessionKind : IDemandKind
{
    /// <inheritdoc />
    public string Id => Confession.KindName;

    /// <inheritdoc />
    public double Weight(SimContext ctx) => ctx.Config.Demands.Confession.Weight;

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

        var cfg = ctx.Config.Demands.Confession;
        var confessor = ctx.Random.Pick(candidates);
        var id = ctx.State.Demands.TakeId();
        confessor.LastConfessionTick = ctx.Tick;
        return new Confession
        {
            Id = id,
            ConfessorId = confessor.Id,
            MadeHungry = confessor.SeenTheft!.Hunger >= ctx.Config.Demands.Trial.MadeHungryMinHunger,
            BreaksAtRaise = DemandFacts.BreaksThisYear(ctx, confessor),
            RaisedTick = ctx.Tick,
            ExpiresTick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.OpenYears * ctx.Clock.TicksPerYear)),
            Title = Text(cfg.Title, confessor),
            Speech = Text(cfg.Speech[id % cfg.Speech.Count], confessor),
            Options =
            [
                new DemandOption(Confession.AbsolveOption, cfg.AbsolveLabel, 0, IsDefault: false, Choosable: true),
                new DemandOption(Confession.PunishOption, cfg.PunishLabel, ctx.Config.DivinePower.SmiteCost, IsDefault: false, Choosable: true),
                new DemandOption(Confession.PenanceOption, cfg.PenanceLabel, 0, IsDefault: true, Choosable: true),
            ],
        };
    }

    /// <inheritdoc />
    public bool IsMoot(SimContext ctx, Demand demand) =>
        ctx.FindVillager(((Confession)demand).ConfessorId) is not { PendingDeath: null };

    /// <inheritdoc />
    public DemandResolution? Apply(SimContext ctx, Demand demand, DemandOption option, bool silent)
    {
        var confession = (Confession)demand;
        var cfg = ctx.Config.Demands.Confession;
        if (ctx.FindVillager(confession.ConfessorId) is not { PendingDeath: null } confessor)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(AnswerDemandCommand), "Too late: they are gone."));
            return null;
        }

        switch (option.Id)
        {
            case Confession.AbsolveOption:
                confessor.Traits.Obedience = Math.Min(1, confessor.Traits.Obedience + cfg.AbsolvedObedience);
                TaleSystem.OnAbsolved(ctx, confessor);
                return new DemandResolution(option.Id, AbsolvingIsRight(cfg, confession) ? DemandJudgment.Right : DemandJudgment.Neutral, Text(cfg.AbsolvedText, confessor));
            case Confession.PunishOption:
                if (!ctx.TrySpendPower(option.Cost, nameof(AnswerDemandCommand)))
                {
                    return null;
                }

                SmiteCommand.Strike(ctx, confessor, guilty: true);
                return Punished(ctx, confession, confessor);
            default:
                confessor.Needs.Happiness = Math.Max(0, confessor.Needs.Happiness - cfg.PenanceHappinessLoss);
                return new DemandResolution(option.Id, DemandJudgment.Neutral, Text(cfg.PenanceText, confessor));
        }
    }

    /// <summary>Hunger excuses the theft; so does a first slip owned up to. Only a well-fed repeat offender's does not.</summary>
    public static bool AbsolvingIsRight(ConfessionConfig cfg, Confession confession) =>
        confession.MadeHungry || confession.BreaksAtRaise < cfg.RepeatOffenderBreaks;

    /// <inheritdoc />
    public void CloseUnanswered(SimContext ctx, Demand demand)
    {
        // Like a trial: the god is never judged for an answer it could no longer give.
    }

    /// <summary>Striking down who confesses with a plain Smite is the same answer as Punish.</summary>
    public DemandResolution? OnSubjectSmitten(SimContext ctx, Demand demand, Villager subject) =>
        Punished(ctx, (Confession)demand, subject);

    private static DemandResolution Punished(SimContext ctx, Confession confession, Villager confessor) =>
        new(Confession.PunishOption, confession.MadeHungry ? DemandJudgment.Wrong : DemandJudgment.Neutral, Text(ctx.Config.Demands.Confession.PunishedText, confessor));

    private static List<Villager> Candidates(SimContext ctx)
    {
        var cfg = ctx.Config.Demands.Confession;
        var state = ctx.State;
        var candidates = new List<Villager>();
        if (!state.IsLawActive(NoStealingLaw.Key))
        {
            return candidates; // no law, no guilt
        }

        foreach (var v in state.Villagers)
        {
            if (v.SeenTheft is { } theft && ctx.Tick - theft.Tick <= cfg.WithinYears * ctx.Clock.TicksPerYear
                && v.Traits.Faith >= cfg.MinFaith && v.Stage != LifeStage.Child && v.PendingDeath is null
                && (v.LastConfessionTick is not { } last || ctx.Tick - last >= cfg.RetryYears * ctx.Clock.TicksPerYear)
                && !state.Demands.Any<Demand>(d => d.SubjectId == v.Id))
            {
                candidates.Add(v);
            }
        }

        return candidates;
    }

    private static string Text(string template, Villager confessor) => ReasonText.Format(template, ("name", confessor.FullName));
}
