using Spg.Core.Model;

namespace Spg.Core.Systems;

/// <summary>
/// Resentment and fear: what a violent death (or siding against a family) takes from people's traits, and the slow
/// wearing off. Each day gives back an equal part of what was taken, so nothing else that changed meanwhile is undone.
/// </summary>
public sealed class FeelingSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        if (!ctx.Clock.IsStartOfDay(ctx.Tick))
        {
            return;
        }

        foreach (var v in ctx.State.Villagers)
        {
            for (var i = v.Feelings.Count - 1; i >= 0; i--)
            {
                var f = v.Feelings[i];
                var faith = f.FaithOwed / f.DaysLeft;
                var obedience = f.ObedienceOwed / f.DaysLeft;
                v.Traits.Faith = Math.Clamp(v.Traits.Faith + faith, 0, 1);
                v.Traits.Obedience = Math.Clamp(v.Traits.Obedience + obedience, 0, 1);
                if (f.DaysLeft == 1)
                {
                    v.Feelings.RemoveAt(i);
                }
                else
                {
                    v.Feelings[i] = f with { DaysLeft = f.DaysLeft - 1, FaithOwed = f.FaithOwed - faith, ObedienceOwed = f.ObedienceOwed - obedience };
                }
            }
        }
    }

    /// <summary>Less faith and obedience for a while. False if they already have a feeling about <paramref name="aboutId"/>.</summary>
    public static bool Resent(SimContext ctx, Villager v, int aboutId, string aboutName, double share)
    {
        var cfg = ctx.Config.Ties.Resentment;
        return Feel(ctx, v, FeelingKind.Resentment, aboutId, aboutName, cfg.Years, -cfg.FaithLoss * share, -cfg.ObedienceLoss * share);
    }

    /// <summary>More obedience for a while. False if they already have a feeling about <paramref name="aboutId"/>.</summary>
    public static bool Frighten(SimContext ctx, Villager v, int aboutId, string aboutName, double share)
    {
        var cfg = ctx.Config.Ties.Fear;
        return Feel(ctx, v, FeelingKind.Fear, aboutId, aboutName, cfg.Years, 0, cfg.ObedienceGain * share);
    }

    /// <summary>What this villager feels about someone, if anything.</summary>
    public static FeelingKind? About(Villager v, int aboutId)
    {
        foreach (var f in v.Feelings)
        {
            if (f.AboutId == aboutId)
            {
                return f.Kind;
            }
        }

        return null;
    }

    private static bool Feel(SimContext ctx, Villager v, FeelingKind kind, int aboutId, string aboutName, double years, double faith, double obedience)
    {
        if (About(v, aboutId) is not null)
        {
            return false;
        }

        var faithBefore = v.Traits.Faith;
        var obedienceBefore = v.Traits.Obedience;
        v.Traits.Faith = Math.Clamp(faithBefore + faith, 0, 1);
        v.Traits.Obedience = Math.Clamp(obedienceBefore + obedience, 0, 1);
        var days = Math.Max(1, (int)Math.Round(years * ctx.Config.Time.DaysPerYear));
        v.Feelings.Add(new Feeling(kind, aboutId, aboutName, days, faithBefore - v.Traits.Faith, obedienceBefore - v.Traits.Obedience));
        return true;
    }
}
