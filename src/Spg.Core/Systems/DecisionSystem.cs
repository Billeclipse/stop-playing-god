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
        var needsHousing = NeedsHousing(ctx);
        var builders = 0;

        foreach (var v in ctx.State.Villagers)
        {
            v.PreviousActivity = v.Activity;
            var canBuild = needsHousing && builders < ctx.Config.Work.MaxBuilders;
            v.Activity = Choose(ctx, v, night, canBuild);
            if (v.Activity == Activity.Build)
            {
                builders++;
            }
        }

        if (!ctx.Clock.CoversHour(ctx.Tick, cfg.ReproduceHour))
        {
            return;
        }

        foreach (var woman in ctx.State.Villagers)
        {
            if (FamilyRules.CanTryForChild(ctx, woman) && woman.Activity != Activity.Eat)
            {
                woman.Activity = Activity.Reproduce;
                ctx.FindVillager(woman.PartnerId)!.Activity = Activity.Reproduce;
            }
        }
    }

    private static Activity Choose(SimContext ctx, Villager v, bool night, bool canBuild)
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

        var work = cfg.WorkWeight * (night ? cfg.NightWorkFactor : 1);
        if (v.Stage != LifeStage.Child)
        {
            Consider(IsBuilder(ctx, v, canBuild) ? Activity.Build : Activity.GatherFood, work);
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
        var crowded = ctx.Census.PeoplePerHouse > work.BuildWhenPeoplePerHouseAbove || ctx.Census.Homeless > 0;
        return crowded && ctx.Census.FoodPerCapita >= work.MinFoodPerCapitaToBuild;
    }

    /// <summary>A stable per-villager role (no randomness) so builders don't flicker between jobs each hour.</summary>
    private static bool IsBuilder(SimContext ctx, Villager v, bool canBuild)
    {
        if (!canBuild)
        {
            return false;
        }

        var hash = unchecked((uint)v.Id * 2654435761u) % 1000u;
        return hash < ctx.Config.Work.BuilderShare * 1000;
    }
}
