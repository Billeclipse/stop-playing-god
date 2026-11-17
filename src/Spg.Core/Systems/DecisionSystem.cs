using Spg.Core.Model;
using Spg.Core.World;

namespace Spg.Core.Systems;

/// <summary>
/// Utility AI: every villager scores eat / sleep / work / socialise and picks the best; eligible couples
/// try for a child at a fixed evening hour. This only records the *intention* – laws may still override it
/// before the activity system carries it out.
/// </summary>
public sealed class DecisionSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var cfg = ctx.Config.Decision;
        var night = ctx.Clock.IsNight(ctx.Tick);
        var builders = NeedsHousing(ctx) ? PickBuilders(ctx) : null;

        foreach (var v in ctx.State.Villagers)
        {
            v.PreviousActivity = v.Activity;
            v.Activity = Choose(ctx, v, night, builders?.Contains(v.Id) == true);
        }

        if (!ctx.Clock.CoversHour(ctx.Tick, cfg.ReproduceHour))
        {
            return;
        }

        foreach (var woman in ctx.State.Villagers)
        {
            if (!FamilyRules.CanTryForChild(ctx, woman) || IsEating(woman))
            {
                continue;
            }

            // Don't pull a hungry partner away from a meal.
            var partner = ctx.FindVillager(woman.PartnerId)!;
            if (!IsEating(partner))
            {
                woman.Activity = Activity.Reproduce;
                partner.Activity = Activity.Reproduce;
            }
        }
    }

    private static bool IsEating(Villager v) => v.Activity is Activity.Eat or Activity.StealFood;

    private static Activity Choose(SimContext ctx, Villager v, bool night, bool isBuilder)
    {
        var cfg = ctx.Config.Decision;
        var n = v.Needs;
        var noise = cfg.Noise;
        var mealCost = ctx.Config.Work.FoodPerMeal * (v.Stage == LifeStage.Child ? ctx.Config.Work.ChildMealFactor : 1);

        var best = Activity.Idle;
        var bestScore = double.MinValue;

        void Consider(Activity activity, double score)
        {
            score += ctx.Random.NextDouble() * noise;
            if (score > bestScore)
            {
                bestScore = score;
                best = activity;
            }
        }

        var eat = n.Hunger >= cfg.EatThreshold && ctx.State.Food >= mealCost ? cfg.EatWeight * n.Hunger / 100 : 0;
        Consider(Activity.Eat, eat);

        var sleep = (cfg.SleepWeight * (100 - n.Energy) / 100) + (night ? cfg.NightSleepBonus : 0);
        if (v.PreviousActivity == Activity.Sleep && n.Energy < cfg.WakeEnergy)
        {
            sleep += cfg.ContinueSleepBonus;
        }

        Consider(Activity.Sleep, sleep);

        // Scarcity makes people work harder: food hovers around the target instead of piling up or collapsing.
        var shortage = Math.Clamp(1 - (ctx.Census.FoodPerCapita / cfg.FoodTargetPerCapita), 0, 1);
        var work = (cfg.WorkWeight + (cfg.WorkUrgencyWeight * shortage)) * (night ? cfg.NightWorkFactor : 1);
        if (v.Stage != LifeStage.Child)
        {
            Consider(isBuilder ? Activity.Build : Activity.GatherFood, work);
        }
        else if (ctx.YearsOld(v) >= ctx.Config.Work.ChildWorkAgeYears)
        {
            Consider(Activity.GatherFood, work);
        }

        Consider(Activity.Socialise, cfg.SocialiseBase + (cfg.SocialiseWeight * (100 - n.Happiness) / 100));

        // Greedy villagers sometimes want more than their share. Whether that is theft depends on the laws.
        var laws = ctx.Config.Laws;
        if (best == Activity.Eat && v.Traits.Greed > laws.GreedStealThreshold &&
            ctx.State.Food >= mealCost * laws.StealMealMultiplier &&
            ctx.Random.Chance(v.Traits.Greed * laws.StealDesire))
        {
            best = Activity.StealFood;
        }

        return best;
    }

    private static bool NeedsHousing(SimContext ctx)
    {
        var work = ctx.Config.Work;
        // Not the average: what counts is whether this morning's rehousing left anyone above capacity (every house
        // with room was too full for them), or anyone without a roof.
        var crowded = ctx.State.HousingShortage > 0 || ctx.Census.Homeless > 0;
        var room = ctx.State.Construction is not null || ctx.Layout.FreePlot(ctx.State) is not null;
        return crowded && room && ctx.Census.FoodPerCapita >= work.MinFoodPerCapitaToBuild;
    }

    /// <summary>
    /// The builders of this tick: <see cref="Builders.Count"/> of the adults (more as the shortage grows), chosen by
    /// a stable hash of their id. Stable (no randomness) so builders don't flicker between jobs each hour, and never
    /// zero while housing is needed, so the First Two always get a second house instead of depending on a lucky id.
    /// </summary>
    private static HashSet<int> PickBuilders(SimContext ctx)
    {
        var work = ctx.Config.Work;
        var adults = ctx.State.Villagers.Where(v => v.Stage != LifeStage.Child).ToList();
        var count = Builders.Count(work, adults.Count, ctx.State.HousingShortage + ctx.Census.Homeless);
        return adults
            .OrderBy(v => unchecked((uint)v.Id * 2654435761u))
            .ThenBy(v => v.Id)
            .Take(count)
            .Select(v => v.Id)
            .ToHashSet();
    }
}
