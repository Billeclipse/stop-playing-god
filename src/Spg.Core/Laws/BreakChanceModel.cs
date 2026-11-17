using Spg.Core.Config;
using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>
/// break chance = f(traits, happiness, crowding, number of active laws, inspiration, mass defiance).
/// Isolated so it can be unit-tested and tuned without touching the compliance loop.
/// </summary>
public static class BreakChanceModel
{
    /// <summary>Chance that <paramref name="v"/> breaks the law with <paramref name="weights"/> at one opportunity.</summary>
    public static double Compute(SimContext ctx, Villager v, LawRuleConfig weights)
    {
        var laws = ctx.Config.Laws;
        var obedience = v.Traits.Obedience;
        if (ctx.Hour < v.InspiredUntilHour)
        {
            obedience = Math.Min(1, obedience + ctx.Config.DivinePower.InspireObedienceBonus);
        }

        var crowdingExcess = Math.Max(0, ctx.Census.OccupancyPerResident - ctx.Config.Needs.ComfortablePeoplePerHouse);
        var chance = weights.BaseChance
                     + (weights.DisobedienceWeight * (1 - obedience))
                     + (weights.FaithlessnessWeight * (1 - v.Traits.Faith))
                     + (weights.GreedWeight * v.Traits.Greed)
                     + (weights.UnhappinessWeight * (1 - (v.Needs.Happiness / 100)))
                     + (weights.CrowdingWeight * crowdingExcess)
                     + (laws.ExtraChancePerActiveLaw * Math.Max(0, ctx.State.ActiveLaws.Count - 1));

        if (ctx.Hour < ctx.State.DefiantUntilHour)
        {
            chance *= ctx.Config.Chaos.Defiance.BreakChanceMultiplier;
        }

        return Math.Clamp(chance, 0, laws.MaxBreakChance);
    }
}
