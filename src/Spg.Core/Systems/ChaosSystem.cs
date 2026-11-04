using Spg.Core.Events;

namespace Spg.Core.Systems;

/// <summary>
/// Computes the town's chaos from crowding, hunger, recent law breaks and unhappiness, lets it drift toward
/// that target, and announces threshold crossings (and the moment the town is lost).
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

        var target = Math.Clamp(Target(ctx), 0, 100);
        var step = cfg.DriftPerHour * h;
        state.Chaos = Math.Clamp(state.Chaos + Math.Clamp(target - state.Chaos, -step, step), 0, 100);

        UpdateBand(ctx);

        if (state.TownLostAtTick is null && state.Chaos >= cfg.LostLevel)
        {
            state.TownLostAtTick = ctx.Tick;
            ctx.Publish(new TownLost(ctx.Tick));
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

        var crowding = Math.Max(0, census.PeoplePerHouse - ctx.Config.Needs.ComfortablePeoplePerHouse) * cfg.CrowdingWeight;
        var hunger = Math.Max(0, census.AverageHunger - cfg.HungerComfort) / (100 - cfg.HungerComfort) * cfg.HungerWeight;
        var laws = ctx.State.LawBreakPressure * cfg.LawBreakWeight;
        var unhappy = Math.Max(0, cfg.HappinessComfort - census.AverageHappiness) / cfg.HappinessComfort * cfg.UnhappinessWeight;
        return crowding + hunger + laws + unhappy;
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
