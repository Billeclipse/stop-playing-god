using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;

namespace Spg.Core.Systems;

/// <summary>
/// Escalating consequences of chaos, rolled once a day: riots (happiness crash), house fires, and – near the end –
/// mass defiance (everyone breaks laws more for a while; before that it moves from friend to friend, see
/// <see cref="RingleaderSystem"/>). Each one feeds back into chaos – that is the spiral. In a lost
/// town riots and fires grow deadlier by the day (<see cref="CollapseFactor"/>) until nobody is left: the run ends
/// by itself if the god does not end it.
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
        var deadlier = CollapseFactor(ctx);
        if (Rolls(ctx, cfg.Riot.MinChaos, cfg.Riot.DailyChance))
        {
            Riot(ctx, cfg.Riot, deadlier);
        }

        if (Rolls(ctx, cfg.Fire.MinChaos, cfg.Fire.DailyChance) && ctx.State.Houses.Count > 1)
        {
            Fire(ctx, cfg.Fire, deadlier);
        }

        if (Rolls(ctx, cfg.Defiance.MinChaos, cfg.Defiance.DailyChance) && ctx.Hour >= ctx.State.DefiantUntilHour)
        {
            var until = ctx.Hour + (long)cfg.Defiance.DurationHours;
            ctx.State.DefiantUntilHour = until;
            AddUnrest(ctx, cfg.UnrestPerDefiance);
            ctx.Publish(new DefianceSpread(ctx.Tick, until));
        }
    }

    /// <summary>
    /// How much deadlier riots and fires are by now: 1 while the town stands, then
    /// <c>collapse.deathGrowthPerDay</c> to the power of the days since it was lost.
    /// </summary>
    public static double CollapseFactor(SimContext ctx) => ctx.State.IsLost
        ? Math.Pow(ctx.Config.Chaos.Collapse.DeathGrowthPerDay, ctx.State.LostTicks / (double)ctx.Clock.TicksPerDay)
        : 1;

    private static void AddUnrest(SimContext ctx, double amount) =>
        ctx.State.Unrest = Math.Min(ctx.Config.Chaos.UnrestMax, ctx.State.Unrest + amount);

    private static bool Rolls(SimContext ctx, double minChaos, double dailyChance) =>
        ctx.State.Chaos >= minChaos && ctx.Random.Chance(dailyChance);

    /// <summary>A riot: everyone loses happiness, some grown-ups may die, food is lost and unrest rises. Also set off by raiders and by cliques.</summary>
    internal static void Riot(SimContext ctx, RiotConfig e, double deadlier, Villager? leader = null, IReadOnlyList<int>? clique = null)
    {
        var deaths = 0;
        var deathChance = Math.Min(1, e.DeathChance * deadlier);
        foreach (var v in ctx.State.Villagers)
        {
            v.Needs.Happiness = Math.Max(0, v.Needs.Happiness - e.HappinessLoss);
            if (v.PendingDeath is null && v.Stage != LifeStage.Child && ctx.Random.Chance(deathChance))
            {
                v.PendingDeath = DeathCause.Riot;
                deaths++;
            }
        }

        ctx.State.Food -= ctx.State.Food * e.FoodLoss;
        AddUnrest(ctx, ctx.Config.Chaos.UnrestPerRiot);
        ctx.Publish(new RiotBroke(ctx.Tick, deaths, leader?.Tile, leader?.Id, clique));
    }

    private static void Fire(SimContext ctx, FireConfig e, double deadlier)
    {
        var house = ctx.Random.Pick(ctx.State.Houses);
        var deaths = 0;
        var deathChance = Math.Min(1, e.DeathChance * deadlier);
        foreach (var v in ctx.State.Villagers.Where(v => v.HomeId == house.Id))
        {
            v.HomeId = null;
            v.Needs.Happiness = Math.Max(0, v.Needs.Happiness - e.HappinessLoss);
            if (v.PendingDeath is null && ctx.Random.Chance(deathChance))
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
