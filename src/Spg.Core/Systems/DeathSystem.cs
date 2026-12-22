using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;

namespace Spg.Core.Systems;

/// <summary>
/// Resolves every death of the tick: old age (rolled once a day), starvation, and anything other systems or
/// commands marked via <see cref="Villager.PendingDeath"/> (smiting, fires…). Runs last so a villager
/// never disappears halfway through a tick.
/// </summary>
public sealed class DeathSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var cfg = ctx.Config.Death;
        var dailyRoll = ctx.Clock.IsStartOfDay(ctx.Tick);

        foreach (var v in ctx.State.Villagers)
        {
            if (v.PendingDeath is not null)
            {
                continue;
            }

            var years = ctx.YearsOld(v);
            if (v.StarvingHours >= cfg.StarvationHoursToDeath)
            {
                v.PendingDeath = DeathCause.Starvation;
            }
            else if (years >= cfg.MaxAgeYears)
            {
                v.PendingDeath = DeathCause.OldAge;
            }
            else if (dailyRoll && v.Stage == LifeStage.Elder)
            {
                var perYear = Math.Min(1, cfg.OldAgeChancePerYear + ((years - ctx.Config.Aging.ElderAgeYears) * cfg.OldAgeChanceIncreasePerYear));
                var perDay = 1 - Math.Pow(1 - perYear, 1.0 / ctx.Config.Time.DaysPerYear);
                if (ctx.Random.Chance(perDay))
                {
                    v.PendingDeath = DeathCause.OldAge;
                }
            }
        }

        ResolvePendingDeaths(ctx);
    }

    /// <summary>Removes every villager with a pending death and publishes the events. Also used by Reset.</summary>
    public static void ResolvePendingDeaths(SimContext ctx)
    {
        var dead = ctx.State.Villagers.Where(v => v.PendingDeath is not null).ToList();
        if (dead.Count == 0)
        {
            return;
        }

        foreach (var v in dead)
        {
            ctx.RemoveVillager(v);
        }

        foreach (var v in dead)
        {
            var cause = v.PendingDeath!.Value;
            var stats = ctx.State.Stats;
            stats.Deaths++;
            stats.DeathsByCause[cause] = stats.DeathsByCause.GetValueOrDefault(cause) + 1;
            ctx.Publish(new VillagerDied(ctx.Tick, v.Id, v.FullName, ctx.YearsOld(v), cause));
        }

        // The living still have their partners and ties to the dead here: that is who mourns.
        MourningSystem.OnDeaths(ctx, dead);
        TieSystem.RemoveDead(ctx, dead);
        foreach (var v in dead)
        {
            if (ctx.FindVillager(v.PartnerId) is { } partner)
            {
                partner.PartnerId = null;
            }
        }
    }
}
