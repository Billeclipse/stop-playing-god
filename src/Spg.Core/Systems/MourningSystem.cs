using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Systems;

/// <summary>
/// Those left behind. A death costs family and friends happiness at once and some of their work for a while, and sends
/// each of them to the temple once. Runs between the decision and the laws, so nobody is judged for kneeling there.
/// </summary>
public sealed class MourningSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var night = ctx.Clock.IsNight(ctx.Tick);
        foreach (var v in ctx.State.Villagers)
        {
            if (v.Griefs.Count > 0)
            {
                v.Griefs.RemoveAll(g => g.UntilHour <= ctx.Hour);
            }

            if (v.Activity is Activity.Eat or Activity.StealFood or Activity.Sleep or Activity.Reproduce)
            {
                continue;
            }

            if (v.TempleVisitDue && !night)
            {
                v.TempleVisitDue = false;
                v.TempleVisitUntilHour = ctx.Hour + ctx.Config.Ties.Mourning.TempleVisitHours;
            }

            if (ctx.Hour < v.TempleVisitUntilHour)
            {
                v.Activity = Activity.Mourn;
            }
        }
    }

    /// <summary>Called by the death system once the dead have left the town, while the living still have their ties to them.</summary>
    public static void OnDeaths(SimContext ctx, IReadOnlyList<Villager> dead)
    {
        var cfg = ctx.Config.Ties.Mourning;
        foreach (var d in dead)
        {
            List<int>? mourners = null;
            foreach (var v in ctx.State.Villagers)
            {
                if (BondTo(v, d) is not { } bond)
                {
                    continue;
                }

                var before = Total(cfg, v, w => w.HappinessLoss);
                v.Griefs.Add(new Grief(d.Id, d.FullName, bond, ctx.Tick, ctx.Hour + ctx.Clock.YearsToHours(Weight(cfg, bond).Years)));
                v.Needs.Happiness = Math.Max(0, v.Needs.Happiness - (Total(cfg, v, w => w.HappinessLoss) - before));
                v.TempleVisitDue = true;
                (mourners ??= new List<int>()).Add(v.Id);
            }

            if (mourners is not null)
            {
                ctx.Publish(new DeathMourned(ctx.Tick, d.Id, d.FullName, mourners));
            }
        }
    }

    /// <summary>The share of their normal work a villager gets done (1 = not mourning).</summary>
    public static double WorkFactor(SimContext ctx, Villager v) =>
        v.Griefs.Count == 0 ? 1 : 1 - Total(ctx.Config.Ties.Mourning, v, w => w.WorkLoss);

    /// <summary>All current losses together, never more than one close loss.</summary>
    private static double Total(MourningConfig cfg, Villager v, Func<GriefWeightConfig, double> part)
    {
        var sum = 0.0;
        foreach (var g in v.Griefs)
        {
            sum += part(Weight(cfg, g.Bond));
        }

        return Math.Min(sum, part(cfg.Close));
    }

    private static GriefWeightConfig Weight(MourningConfig cfg, Bond bond) => bond is Bond.Partner or Bond.Child ? cfg.Close : cfg.Light;

    private static Bond? BondTo(Villager v, Villager dead) =>
        v.PartnerId == dead.Id ? Bond.Partner
        : dead.MotherId == v.Id || dead.FatherId == v.Id ? Bond.Child
        : v.MotherId == dead.Id || v.FatherId == dead.Id ? Bond.Parent
        : v.Ties.Exists(t => t.OtherId == dead.Id && t.Kind == TieKind.Friend) ? Bond.Friend
        : null;
}
