using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Systems;

namespace Spg.Core.World;

/// <summary>Who may hold a grudge and how one is taken – shared by everything that gives one (thefts, fights, trials).</summary>
public static class GrudgeRules
{
    public static bool Holds(Villager v, int otherId)
    {
        foreach (var t in v.Ties)
        {
            if (t.OtherId == otherId && t.Kind == TieKind.Grudge)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// <paramref name="holder"/> takes a grudge against <paramref name="target"/>, or an old one is fresh again (it keeps
    /// its date and cause: that is where it began). At the cap the weakest gives way. False – and nothing changes – for
    /// close kin, friends and children.
    /// </summary>
    public static bool Take(SimContext ctx, Villager holder, Villager target, TieCause cause)
    {
        var cfg = ctx.Config.Ties;
        var max = holder.Stage == LifeStage.Child ? cfg.ChildMaxGrudges : cfg.AdultMaxGrudges;
        if (max == 0 || holder == target || target.Stage == LifeStage.Child || FamilyRules.AreKin(holder, target))
        {
            return false;
        }

        var weakest = -1;
        var count = 0;
        for (var i = 0; i < holder.Ties.Count; i++)
        {
            var t = holder.Ties[i];
            if (t.OtherId == target.Id)
            {
                if (t.Kind == TieKind.Friend)
                {
                    return false;
                }

                holder.Ties[i] = t with { Strength = 1 };
                return true;
            }

            if (t.Kind == TieKind.Grudge)
            {
                count++;
                weakest = weakest < 0 || t.Strength < holder.Ties[weakest].Strength ? i : weakest;
            }
        }

        if (count >= max)
        {
            ctx.Publish(new TieEnded(ctx.Tick, holder.Id, holder.Ties[weakest].OtherId, TieKind.Grudge));
            holder.Ties.RemoveAt(weakest);
        }

        holder.Ties.Add(new Tie(target.Id, TieKind.Grudge, 1, ctx.Tick, cause));
        ctx.Publish(new TieFormed(ctx.Tick, holder.Id, target.Id, TieKind.Grudge));
        return true;
    }
}
