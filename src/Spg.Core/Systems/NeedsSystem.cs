using Spg.Core.Model;

namespace Spg.Core.Systems;

/// <summary>
/// Needs decay with time: people get hungry and tired, and their happiness drifts toward what their
/// circumstances (food, rest, crowding, home, faith) deserve. Also tracks starvation time.
/// </summary>
public sealed class NeedsSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var cfg = ctx.Config.Needs;
        double h = ctx.HoursPerTick;
        var fear = ctx.State.Chaos * cfg.ChaosUnhappinessPerPoint;
        var activeLaws = ctx.State.ActiveLaws.Count;

        foreach (var v in ctx.State.Villagers)
        {
            var n = v.Needs;
            var sleeping = v.Activity == Activity.Sleep;

            var hungerRate = cfg.HungerPerHour * (sleeping ? cfg.SleepingHungerFactor : 1) *
                             (v.Stage == LifeStage.Child ? cfg.ChildHungerFactor : 1);
            n.Hunger = Math.Clamp(n.Hunger + (hungerRate * h), 0, 100);

            var working = v.Activity is Activity.GatherFood or Activity.Build;
            var energyDelta = sleeping
                ? cfg.SleepEnergyRegenPerHour
                : -(working ? cfg.WorkingEnergyDecayPerHour : cfg.EnergyDecayPerHour);
            n.Energy = Math.Clamp(n.Energy + (energyDelta * h), 0, 100);

            var home = ctx.FindHouse(v.HomeId);
            var crowding = home is null ? 0 : Math.Max(0, ctx.Census.Occupancy(home.Id) - cfg.ComfortablePeoplePerHouse) * cfg.CrowdingUnhappinessPerPerson;
            var target = cfg.BaseHappiness
                         - (Math.Max(0, n.Hunger - cfg.HungryThreshold) * cfg.HungerUnhappinessPerPoint)
                         - (Math.Max(0, cfg.TiredThreshold - n.Energy) * cfg.TiredUnhappinessPerPoint)
                         - crowding
                         - (home is null ? cfg.HomelessUnhappiness : 0)
                         - (activeLaws * cfg.LawBurdenPerLaw * (1 - v.Traits.Obedience))
                         - fear
                         + (v.Traits.Faith * cfg.FaithHappinessBonus);
            target = Math.Clamp(target, 0, 100);
            var step = cfg.HappinessDriftPerHour * h;
            n.Happiness = Math.Clamp(n.Happiness + Math.Clamp(target - n.Happiness, -step, step), 0, 100);

            v.StarvingHours = n.Hunger >= 100 ? v.StarvingHours + h : 0;
        }
    }
}
