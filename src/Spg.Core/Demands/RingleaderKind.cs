using Spg.Core.Commands;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.World;

namespace Spg.Core.Demands;

/// <summary>
/// Ringleaders before the god (docs/design-v0.3.md §B6): strike them down, touch their heart, or let it burn out. Conscience
/// asks one thing: talk is no crime, so smiting someone who never broke a law is wrong.
/// </summary>
public sealed class RingleaderKind : IDemandKind
{
    /// <inheritdoc />
    public string Id => Ringleader.KindName;

    /// <inheritdoc />
    public double Weight(SimContext ctx) => ctx.Config.Demands.Ringleader.Weight;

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

        var cfg = ctx.Config.Demands.Ringleader;
        var leader = ctx.Random.Pick(candidates);
        var id = ctx.State.Demands.TakeId();
        ctx.State.LastRingleaderTick = ctx.Tick;
        return new Ringleader
        {
            Id = id,
            LeaderId = leader.Id,
            RaisedTick = ctx.Tick,
            ExpiresTick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.OpenYears * ctx.Clock.TicksPerYear)),
            Title = Text(cfg.Title, leader),
            Speech = Text(cfg.Speech[id % cfg.Speech.Count], leader),
            Options =
            [
                new DemandOption(Ringleader.SmiteOption, cfg.SmiteLabel, ctx.Config.DivinePower.SmiteCost, IsDefault: false, Choosable: true),
                new DemandOption(Ringleader.InspireOption, cfg.InspireLabel, ctx.Config.DivinePower.InspireOneCost, IsDefault: false, Choosable: true),
                new DemandOption(Ringleader.BurnOutOption, cfg.BurnOutLabel, 0, IsDefault: true, Choosable: true),
            ],
        };
    }

    /// <inheritdoc />
    public bool IsMoot(SimContext ctx, Demand demand) => ctx.FindVillager(((Ringleader)demand).LeaderId) is not { PendingDeath: null };

    /// <inheritdoc />
    public DemandResolution? Apply(SimContext ctx, Demand demand, DemandOption option, bool silent)
    {
        var cfg = ctx.Config.Demands.Ringleader;
        if (ctx.FindVillager(((Ringleader)demand).LeaderId) is not { PendingDeath: null } leader)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(AnswerDemandCommand), "Too late: they are gone."));
            return null;
        }

        if (!ctx.TrySpendPower(option.Cost, nameof(AnswerDemandCommand)))
        {
            return null;
        }

        switch (option.Id)
        {
            case Ringleader.SmiteOption:
                SmiteCommand.Strike(ctx, leader, guilty: leader.LawsBroken > 0);
                return Smitten(ctx, leader);
            case Ringleader.InspireOption:
                InspireVillagerCommand.Give(ctx, leader);
                return new DemandResolution(option.Id, DemandJudgment.Neutral, Text(cfg.InspiredText, leader));
            default:
                return new DemandResolution(option.Id, DemandJudgment.Neutral, Text(cfg.BurnOutText, leader));
        }
    }

    /// <inheritdoc />
    public void CloseUnanswered(SimContext ctx, Demand demand)
    {
        // Like a trial: the god is never judged for an answer it could no longer give.
    }

    /// <summary>Striking them down with a plain Smite is the same answer as the card's.</summary>
    public DemandResolution? OnSubjectSmitten(SimContext ctx, Demand demand, Villager subject) => Smitten(ctx, subject);

    private static DemandResolution Smitten(SimContext ctx, Villager leader) =>
        new(Ringleader.SmiteOption, leader.LawsBroken == 0 ? DemandJudgment.Wrong : DemandJudgment.Neutral, Text(ctx.Config.Demands.Ringleader.SmittenText, leader));

    private static List<Villager> Candidates(SimContext ctx)
    {
        var cfg = ctx.Config.Demands.Ringleader;
        var state = ctx.State;
        var candidates = new List<Villager>();
        if (state.ActiveLaws.Count == 0 || (state.LastRingleaderTick is { } last && ctx.Tick - last < cfg.CooldownYears * ctx.Clock.TicksPerYear))
        {
            return candidates; // no law, nothing to defy
        }

        foreach (var v in state.Villagers)
        {
            if (v.PendingDeath is null && Roles.IsRingleader(ctx, v) && DemandFacts.Stirred(ctx, v).Stirred >= cfg.MinStirred
                && !state.Demands.Any<Demand>(d => d.SubjectId == v.Id))
            {
                candidates.Add(v);
            }
        }

        return candidates;
    }

    private static string Text(string template, Villager leader) => ReasonText.Format(template, ("name", leader.FullName));
}
