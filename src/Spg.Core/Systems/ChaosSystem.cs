using Spg.Core.Events;

namespace Spg.Core.Systems;

/// <summary>
/// Computes the town's chaos from crowding, hunger, recent law breaks and unhappiness, lets it drift toward
/// that target, and announces threshold crossings (and the moment the town is lost). Once lost, chaos stays at the
/// lost level: the town that follows is emptying, and its quiet is not peace.
/// </summary>
public sealed class ChaosSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var cfg = ctx.Config.Chaos;
        var state = ctx.State;
        double h = ctx.HoursPerTick;

        state.LawBreakPressure *= Math.Pow(1 - cfg.LawBreakDecayPerHour, h);
        if (ctx.Clock.IsStartOfDay(ctx.Tick))
        {
            state.Unrest *= 1 - cfg.UnrestDecayPerDay;
        }

        if (state.IsLost)
        {
            // Lost for good: fewer people would read as a calmer town, the riots would stop and the last few would
            // linger for decades. Chaos no longer follows the town – it stays where it fell.
            state.Chaos = Math.Max(state.Chaos, cfg.LostLevel);
        }
        else
        {
            var target = Math.Clamp(Target(ctx), 0, 100);
            var step = cfg.DriftPerHour * h;
            state.Chaos = Math.Clamp(state.Chaos + Math.Clamp(target - state.Chaos, -step, step), 0, 100);
        }

        UpdateBand(ctx);

        UpdateLost(ctx);
    }

    /// <summary>
    /// Latch: lost at <c>lostLevel</c>, and lost for good – they no longer hear the god (commands other than THE RESET
    /// are rejected), so there is nothing left to recover with. Suffering (<see cref="Model.TownState.LostTicks"/>)
    /// counts every tick after that, and the same count drives the collapse (<see cref="ChaosEventSystem.CollapseFactor"/>).
    /// </summary>
    public static void UpdateLost(SimContext ctx)
    {
        var cfg = ctx.Config.Chaos;
        var state = ctx.State;
        if (!state.IsLost && state.Chaos >= cfg.LostLevel)
        {
            state.IsLost = true;
            state.FirstLostTick ??= ctx.Tick;
            ctx.Publish(new TownLost(ctx.Tick));
        }

        if (state.IsLost)
        {
            state.LostTicks++;
        }
    }

    /// <summary>The level chaos is heading toward, before clamping.</summary>
    public static double Target(SimContext ctx)
    {
        var cfg = ctx.Config.Chaos;
        var census = ctx.Census;
        if (census.Population == 0)
        {
            return 0;
        }

        // Diminishing curves (log / square root) on the two quantities that grow exponentially with population,
        // so steady exponential growth reads as steadily rising chaos instead of a late cliff.
        var crowding = Math.Log(Math.Max(1, census.OccupancyPerResident / ctx.Config.Needs.ComfortablePeoplePerHouse)) * cfg.CrowdingWeight;
        var hunger = census.ShareAtOrAboveHunger(cfg.HungryLevel) * cfg.HungerWeight;
        var laws = Math.Sqrt(ctx.State.LawBreakPressure) * cfg.LawBreakWeight;
        var unhappy = Math.Max(0, cfg.HappinessComfort - census.AverageHappiness) / cfg.HappinessComfort * cfg.UnhappinessWeight;
        return ((crowding + hunger + unhappy) * SizeFactor(cfg, census.Population)) + laws + (ctx.State.Unrest * cfg.UnrestWeight);
    }

    /// <summary>minSizeFactor at 2 people rising (log scale) to 1 at sizeReferencePopulation.</summary>
    public static double SizeFactor(Config.ChaosConfig cfg, int population)
    {
        if (population <= 2 || cfg.SizeReferencePopulation <= 2)
        {
            return population <= 2 ? cfg.MinSizeFactor : 1;
        }

        var t = Math.Clamp(Math.Log(population / 2.0) / Math.Log(cfg.SizeReferencePopulation / 2.0), 0, 1);
        return cfg.MinSizeFactor + ((1 - cfg.MinSizeFactor) * t);
    }

    private static void UpdateBand(SimContext ctx)
    {
        var thresholds = ctx.Config.Chaos.Thresholds;
        var state = ctx.State;
        var band = -1;
        for (var i = 0; i < thresholds.Count; i++)
        {
            if (state.Chaos >= thresholds[i])
            {
                band = i;
            }
        }

        while (band > state.ChaosBand)
        {
            state.ChaosBand++;
            ctx.Publish(new ChaosThresholdCrossed(ctx.Tick, thresholds[state.ChaosBand], Rising: true));
        }

        while (band < state.ChaosBand)
        {
            ctx.Publish(new ChaosThresholdCrossed(ctx.Tick, thresholds[state.ChaosBand], Rising: false));
            state.ChaosBand--;
        }
    }
}
