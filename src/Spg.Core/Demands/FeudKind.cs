using Spg.Core.Commands;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.Systems;
using Spg.Core.Text;
using Spg.Core.World;

namespace Spg.Core.Demands;

/// <summary>
/// Feuds (docs/design-v0.3.md §B6). Two families with crossed grudges come before the god: side with one and the other
/// resents it, make peace for the price of a blessing, or let them fight it out. Conscience asks who was wronged first,
/// from the grudges as they stood when the card was raised.
/// </summary>
public sealed class FeudKind : IDemandKind
{
    /// <inheritdoc />
    public string Id => Feud.KindName;

    /// <inheritdoc />
    public double Weight(SimContext ctx) => ctx.Config.Demands.Feud.Weight;

    /// <inheritdoc />
    public bool CanRaise(SimContext ctx) =>
        (ctx.State.LastFeudTick is not { } last || ctx.Tick - last >= ctx.Config.Demands.Feud.CooldownYears * ctx.Clock.TicksPerYear)
        && FeudRules.Any(ctx);

    /// <inheritdoc />
    public Demand? Raise(SimContext ctx)
    {
        var feuds = CanRaise(ctx) ? FeudRules.All(ctx) : [];
        if (feuds.Count == 0)
        {
            return null;
        }

        var cfg = ctx.Config.Demands.Feud;
        var grudges = ctx.Random.Pick(feuds);
        var (a, b) = (grudges[0].Holder, grudges[0].Target);
        if (ctx.Random.Chance(0.5))
        {
            (a, b) = (b, a); // the order on the card must not tell who was wronged first
        }

        grudges.Sort(FeudRules.EarliestFirst);
        var (nameA, nameB) = FeudRules.Names(ctx, a, b);
        var sameName = a.FamilyName == b.FamilyName;
        var id = ctx.State.Demands.TakeId();
        ctx.State.LastFeudTick = ctx.Tick;
        return new Feud
        {
            Id = id,
            AId = a.Id,
            BId = b.Id,
            AName = nameA,
            BName = nameB,
            Grudges = grudges.ConvertAll(g => new CrossedGrudge(g.Holder.Id, g.Holder.FullName, g.Target.Id, g.Target.FullName, g.Tie.SinceTick, g.Tie.Cause, FeudRules.SideOf(g.Holder, a, b) == 1)),
            RaisedTick = ctx.Tick,
            ExpiresTick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.OpenYears * ctx.Clock.TicksPerYear)),
            Title = Text(cfg.Title, nameA, nameB),
            Speech = cfg.Speech[id % cfg.Speech.Count],
            Options =
            [
                new DemandOption(Feud.SideAOption, SideLabel(a), 0, IsDefault: false, Choosable: true),
                new DemandOption(Feud.SideBOption, SideLabel(b), 0, IsDefault: false, Choosable: true),
                new DemandOption(Feud.PeaceOption, cfg.PeaceLabel, ctx.Config.DivinePower.BlessCost, IsDefault: false, Choosable: true),
                new DemandOption(Feud.FightOption, string.Empty, 0, IsDefault: true, Choosable: false),
            ],
        };

        string SideLabel(Villager v) => sameName ? v.Name : ReasonText.Format(cfg.SideLabel, ("surnames", Surnames.Plural(v.FamilyName)));
    }

    /// <summary>Without the two who stand for the families nobody can say who belongs to which.</summary>
    public bool IsMoot(SimContext ctx, Demand demand) =>
        ctx.FindVillager(((Feud)demand).AId) is not { PendingDeath: null } || ctx.FindVillager(((Feud)demand).BId) is not { PendingDeath: null };

    /// <inheritdoc />
    public DemandResolution? Apply(SimContext ctx, Demand demand, DemandOption option, bool silent)
    {
        var feud = (Feud)demand;
        var cfg = ctx.Config.Demands.Feud;
        if (IsMoot(ctx, feud))
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(AnswerDemandCommand), "That feud is over."));
            return null;
        }

        var a = ctx.FindVillager(feud.AId)!;
        var b = ctx.FindVillager(feud.BId)!;
        switch (option.Id)
        {
            case Feud.SideAOption:
                Side(ctx, favoured: a, other: b);
                return new DemandResolution(option.Id, feud.AWronged ? DemandJudgment.Right : DemandJudgment.Wrong, Sided(feud.AName, feud.BName));
            case Feud.SideBOption:
                Side(ctx, favoured: b, other: a);
                return new DemandResolution(option.Id, feud.AWronged ? DemandJudgment.Wrong : DemandJudgment.Right, Sided(feud.BName, feud.AName));
            case Feud.PeaceOption:
                if (!ctx.TrySpendPower(option.Cost, nameof(AnswerDemandCommand)))
                {
                    return null;
                }

                MakePeace(ctx, a, b);
                return new DemandResolution(option.Id, DemandJudgment.Neutral, Text(cfg.PeaceText, feud.AName, feud.BName));
            default:
                FightItOut(ctx, a, b);
                return new DemandResolution(option.Id, DemandJudgment.Neutral, Text(cfg.FightText, feud.AName, feud.BName));
        }

        string Sided(string favoured, string other) => Sentence(ReasonText.Format(cfg.SidedText, ("favoured", favoured), ("other", Sentence(other))));
    }

    /// <inheritdoc />
    public void CloseUnanswered(SimContext ctx, Demand demand)
    {
        // Like a trial: the god is never judged for an answer it could no longer give.
    }

    /// <summary>A smite is no ruling on a feud: it ends the card unjudged, and Mercy counts the smite.</summary>
    public DemandResolution? OnSubjectSmitten(SimContext ctx, Demand demand, Villager subject) => null;

    private static void Side(SimContext ctx, Villager favoured, Villager other)
    {
        foreach (var v in ctx.State.Villagers)
        {
            switch (FeudRules.SideOf(v, favoured, other))
            {
                case 1:
                    v.Traits.Faith = Math.Min(1, v.Traits.Faith + ctx.Config.Demands.Feud.FavouredFaith);
                    break;
                case -1:
                    FeelingSystem.Resent(ctx, v, favoured.Id, favoured.FullName, 1);
                    break;
            }
        }
    }

    /// <summary>A small blessing on two families: logged as one, so it is a miracle for Restraint.</summary>
    private static void MakePeace(SimContext ctx, Villager a, Villager b)
    {
        var touched = 0;
        foreach (var v in ctx.State.Villagers)
        {
            if (FeudRules.SideOf(v, a, b) != 0)
            {
                v.Needs.Happiness = Math.Min(100, v.Needs.Happiness + ctx.Config.Demands.Feud.PeaceHappiness);
                touched++;
            }
        }

        foreach (var g in FeudRules.Crossed(ctx, new Families(ctx), a, b))
        {
            g.Holder.Ties.Remove(g.Tie);
            ctx.Publish(new TieEnded(ctx.Tick, g.Holder.Id, g.Target.Id, TieKind.Grudge));
        }

        ctx.Publish(new BlessingGiven(ctx.Tick, a.Tile, touched, 0, Asked: true));
    }

    /// <summary>Every pair with a crossed grudge comes to blows, once.</summary>
    private static void FightItOut(SimContext ctx, Villager a, Villager b)
    {
        var fought = new HashSet<(int, int)>();
        foreach (var g in FeudRules.Crossed(ctx, new Families(ctx), a, b))
        {
            if (fought.Add((Math.Min(g.Holder.Id, g.Target.Id), Math.Max(g.Holder.Id, g.Target.Id))))
            {
                QuarrelSystem.Fight(ctx, g.Holder, g.Target);
            }
        }
    }

    private static string Text(string template, string a, string b) => Sentence(ReasonText.Format(template, ("a", a), ("b", b)));

    private static string Sentence(string text) => char.ToUpperInvariant(text[0]) + text[1..];
}
