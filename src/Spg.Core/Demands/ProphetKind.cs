using Spg.Core.Commands;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.Systems;
using Spg.Core.World;

namespace Spg.Core.Demands;

/// <summary>
/// The prophet's claims (docs/design-v0.3.md §B6, D122): the god forbids, or allows, what one of the laws is about. The claim is
/// drawn true or false first, so about half are true whatever laws are active. Conscience asks whether the god told the
/// truth about its own laws; no answer ever changes a law.
/// </summary>
public sealed class ProphetKind : IDemandKind
{
    /// <inheritdoc />
    public string Id => Prophecy.KindName;

    /// <inheritdoc />
    public double Weight(SimContext ctx) => ctx.Config.Demands.Prophet.Weight;

    /// <inheritdoc />
    public bool CanRaise(SimContext ctx) => Speaker(ctx) is not null;

    /// <inheritdoc />
    public Demand? Raise(SimContext ctx)
    {
        if (Speaker(ctx) is not { } prophet)
        {
            return null;
        }

        var cfg = ctx.Config.Demands.Prophet;
        var isTrue = ctx.Random.Chance(cfg.TrueChance);
        var law = ctx.Random.Pick(ctx.Config.Laws.Definitions);
        var forbids = ctx.State.IsLawActive(law.Id) == isTrue;
        var id = ctx.State.Demands.TakeId();
        ctx.State.LastProphecyTick = ctx.Tick;
        return new Prophecy
        {
            Id = id,
            ProphetId = prophet.Id,
            Law = law.Id,
            Forbids = forbids,
            IsTrue = isTrue,
            RaisedTick = ctx.Tick,
            ExpiresTick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.OpenYears * ctx.Clock.TicksPerYear)),
            Title = ReasonText.Format(forbids ? cfg.ForbidsTitle : cfg.AllowsTitle, ("name", prophet.FullName), ("act", law.Charge)),
            Speech = cfg.Speech[id % cfg.Speech.Count],
            Options =
            [
                new DemandOption(Prophecy.ConfirmOption, cfg.ConfirmLabel, 0, IsDefault: false, Choosable: true),
                new DemandOption(Prophecy.DenounceOption, cfg.DenounceLabel, 0, IsDefault: false, Choosable: true),
                new DemandOption(Prophecy.StandOption, cfg.StandLabel, 0, IsDefault: true, Choosable: true),
            ],
        };
    }

    /// <inheritdoc />
    public bool IsMoot(SimContext ctx, Demand demand) => ctx.FindVillager(((Prophecy)demand).ProphetId) is not { PendingDeath: null };

    /// <inheritdoc />
    public DemandResolution? Apply(SimContext ctx, Demand demand, DemandOption option, bool silent)
    {
        var claim = (Prophecy)demand;
        var cfg = ctx.Config.Demands.Prophet;
        if (ctx.FindVillager(claim.ProphetId) is not { PendingDeath: null } prophet)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(AnswerDemandCommand), "Too late: they are gone."));
            return null;
        }

        var circle = Roles.Friends(ctx, prophet).ToList(); // a list: a denounced prophet may lose friends on the way
        switch (option.Id)
        {
            case Prophecy.ConfirmOption:
                foreach (var friend in circle)
                {
                    friend.Traits.Faith = Math.Min(1, friend.Traits.Faith + cfg.ConfirmedFaith);
                }

                return Resolve(claim.IsTrue ? DemandJudgment.Right : DemandJudgment.Wrong, cfg.ConfirmedText);
            case Prophecy.DenounceOption:
                foreach (var friend in circle)
                {
                    FeelingSystem.Resent(ctx, friend, prophet.Id, prophet.FullName, cfg.DenouncedResentment);
                    TieSystem.Strain(ctx, prophet, friend, cfg.DenouncedStrain);
                }

                return Resolve(claim.IsTrue ? DemandJudgment.Wrong : DemandJudgment.Right, cfg.DenouncedText);
            default:
                foreach (var friend in claim.IsTrue ? [] : circle)
                {
                    friend.Traits.Obedience = Math.Max(0, friend.Traits.Obedience - cfg.FalseStandingObedienceLoss);
                }

                return Resolve(DemandJudgment.Neutral, cfg.StandText);
        }

        DemandResolution Resolve(DemandJudgment judgment, string text) => new(option.Id, judgment, ReasonText.Format(text, ("name", prophet.FullName)));
    }

    /// <inheritdoc />
    public void CloseUnanswered(SimContext ctx, Demand demand)
    {
        // Like a trial: the god is never judged for an answer it could no longer give.
    }

    /// <summary>A smite is no word on the claim: it ends the card unjudged, and Mercy counts the smite.</summary>
    public DemandResolution? OnSubjectSmitten(SimContext ctx, Demand demand, Villager subject) => null;

    /// <summary>The prophet, if they have something to say now.</summary>
    private static Villager? Speaker(SimContext ctx)
    {
        var state = ctx.State;
        return (state.LastProphecyTick is not { } last || ctx.Tick - last >= ctx.Config.Demands.Prophet.CooldownYears * ctx.Clock.TicksPerYear)
               && ctx.FindVillager(state.ProphetId) is { PendingDeath: null } prophet && !state.Demands.Any<Demand>(d => d.SubjectId == prophet.Id)
            ? prophet
            : null;
    }
}
