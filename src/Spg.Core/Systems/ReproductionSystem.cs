using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;

namespace Spg.Core.Systems;

/// <summary>
/// Couples who spent this tick trying for a child (and were not stopped by a law) may conceive.
/// Children are born immediately (no pregnancy phase in the prototype), then the mother rests for a cooldown.
/// </summary>
public sealed class ReproductionSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var cfg = ctx.Config.Reproduction;
        var births = new List<Villager>();

        foreach (var mother in ctx.State.Villagers)
        {
            if (mother.Sex != Sex.Female || mother.Activity != Activity.Reproduce)
            {
                continue;
            }

            var father = ctx.FindVillager(mother.PartnerId);
            if (father is null || father.Activity != Activity.Reproduce)
            {
                continue;
            }

            if (ctx.State.Villagers.Count + births.Count >= cfg.PopulationCap)
            {
                break;
            }

            var fertility = (mother.Traits.Fertility + father.Traits.Fertility) / 2;
            var factor = cfg.MinFertilityFactor + ((cfg.MaxFertilityFactor - cfg.MinFertilityFactor) * fertility);
            if (!ctx.Random.Chance(cfg.ChancePerAttempt * factor))
            {
                continue;
            }

            var child = ctx.Factory.CreateChild(ctx.State, mother, father);
            mother.ChildrenCount++;
            father.ChildrenCount++;
            mother.ChildrenWithPartner++;
            father.ChildrenWithPartner++;
            mother.FertileAfterHour = ctx.Hour + (long)(cfg.CooldownDays * ctx.Clock.HoursPerDay);
            births.Add(child);
        }

        foreach (var child in births)
        {
            ctx.AddVillager(child);
            ctx.State.Stats.Births++;
            ctx.Publish(new VillagerBorn(ctx.Tick, child.Id, child.MotherId!.Value, child.FatherId!.Value));
        }
    }
}
