using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;

namespace Spg.Core.Systems;

/// <summary>
/// Escalating consequences of chaos, rolled once a day: riots (happiness crash), house fires, and mass
/// defiance (everyone breaks laws more for a while). Each one feeds back into chaos – that is the spiral.
/// </summary>
public sealed class ChaosEventSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        if (!ctx.Clock.IsStartOfDay(ctx.Tick) || ctx.State.Villagers.Count == 0)
        {
            return;
        }

        var cfg = ctx.Config.Chaos;
        if (Rolls(ctx, cfg.Riot.MinChaos, cfg.Riot.DailyChance))
        {
            Riot(ctx, cfg.Riot);
        }

        if (Rolls(ctx, cfg.Fire.MinChaos, cfg.Fire.DailyChance) && ctx.State.Houses.Count > 1)
        {
            Fire(ctx, cfg.Fire);
        }

        if (Rolls(ctx, cfg.Defiance.MinChaos, cfg.Defiance.DailyChance) && ctx.Hour >= ctx.State.DefiantUntilHour)
        {
            var until = ctx.Hour + (long)cfg.Defiance.DurationHours;
            ctx.State.DefiantUntilHour = until;
            AddUnrest(ctx, cfg.UnrestPerDefiance);
            ctx.Publish(new DefianceSpread(ctx.Tick, until));
        }
    }

    private static void AddUnrest(SimContext ctx, double amount) =>
        ctx.State.Unrest = Math.Min(ctx.Config.Chaos.UnrestMax, ctx.State.Unrest + amount);

    private static bool Rolls(SimContext ctx, double minChaos, double dailyChance) =>
        ctx.State.Chaos >= minChaos && ctx.Random.Chance(dailyChance);

    private static void Riot(SimContext ctx, RiotConfig e)
    {
        var deaths = 0;
        foreach (var v in ctx.State.Villagers)
        {
            v.Needs.Happiness = Math.Max(0, v.Needs.Happiness - e.HappinessLoss);
            if (v.PendingDeath is null && v.Stage != LifeStage.Child && ctx.Random.Chance(e.DeathChance))
            {
                v.PendingDeath = DeathCause.Riot;
                deaths++;
            }
        }

        ctx.State.Food -= ctx.State.Food * e.FoodLoss;
        AddUnrest(ctx, ctx.Config.Chaos.UnrestPerRiot);
        ctx.Publish(new RiotBroke(ctx.Tick, deaths));
    }

    private static void Fire(SimContext ctx, FireConfig e)
    {
        var house = ctx.Random.Pick(ctx.State.Houses);
        var deaths = 0;
        foreach (var v in ctx.State.Villagers.Where(v => v.HomeId == house.Id))
        {
            v.HomeId = null;
            v.Needs.Happiness = Math.Max(0, v.Needs.Happiness - e.HappinessLoss);
            if (v.PendingDeath is null && ctx.Random.Chance(e.DeathChance))
            {
                v.PendingDeath = DeathCause.Fire;
                deaths++;
            }
        }

        ctx.State.Houses.Remove(house);
        ctx.State.Food -= ctx.State.Food * e.FoodLoss;
        AddUnrest(ctx, ctx.Config.Chaos.UnrestPerFire);
        ctx.Publish(new HouseBurned(ctx.Tick, house.Id, house.Tile, deaths));
    }
}
