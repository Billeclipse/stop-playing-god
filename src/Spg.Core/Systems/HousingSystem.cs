using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.World;

namespace Spg.Core.Systems;

/// <summary>
/// Social structure: singles pair up once a day (the man moves in with the woman) and wanderers arrive when
/// someone has nobody to pair with. Who lives where afterwards is <see cref="RehousingSystem"/>'s job.
/// </summary>
public sealed class HousingSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        if (ctx.Clock.IsStartOfDay(ctx.Tick))
        {
            PairSingles(ctx);
        }
    }

    private static void PairSingles(SimContext ctx)
    {
        var cfg = ctx.Config.Housing;
        var women = new List<Villager>();
        var men = new List<Villager>();
        foreach (var v in ctx.State.Villagers)
        {
            if (FamilyRules.IsSingleAdult(ctx, v))
            {
                (v.Sex == Sex.Female ? women : men).Add(v);
            }
        }

        ctx.Random.Shuffle(women);
        var lonely = 0;
        var compatible = new List<Villager>();
        foreach (var woman in women)
        {
            // Exact, not sampled: whether anyone could pair with her decides loneliness (and so wanderers).
            compatible.Clear();
            foreach (var man in men)
            {
                if (FamilyRules.CanPair(woman, man))
                {
                    compatible.Add(man);
                }
            }

            if (compatible.Count == 0)
            {
                lonely++;
                continue;
            }

            if (!ctx.Random.Chance(cfg.PairingChancePerDay))
            {
                continue;
            }

            var match = ctx.Random.Pick(compatible);
            men.Remove(match);
            woman.PartnerId = match.Id;
            match.PartnerId = woman.Id;
            match.HomeId = woman.HomeId ?? match.HomeId;
            woman.HomeId ??= match.HomeId;
            woman.ChildrenWithPartner = 0;
            match.ChildrenWithPartner = 0;
            ctx.State.Stats.CouplesFormed++;
            ctx.Publish(new CoupleFormed(ctx.Tick, woman.Id, match.Id));
        }

        // Men nobody could pair with also count as lonely (e.g. only sisters around).
        foreach (var man in men)
        {
            if (!women.Exists(w => w.PartnerId is null && FamilyRules.CanPair(w, man)))
            {
                lonely++;
            }
        }

        MaybeWandererArrives(ctx, lonely, women, men);
    }

    private static void MaybeWandererArrives(SimContext ctx, int lonely, List<Villager> women, List<Villager> men)
    {
        // Nobody settles in a lost town (and the last lonely survivor must not keep drawing newcomers to it).
        var cfg = ctx.Config.Immigration;
        if (ctx.State.IsLost || lonely == 0 || ctx.State.Villagers.Count >= cfg.MaxPopulation || !ctx.Random.Chance(cfg.DailyChance))
        {
            return;
        }

        // Come as the sex that is most needed.
        var singlesWomen = women.Count(w => w.PartnerId is null);
        var sex = singlesWomen > men.Count ? Sex.Male : singlesWomen < men.Count ? Sex.Female : (ctx.Random.Chance(0.5) ? Sex.Female : Sex.Male);
        var ageHours = ctx.Clock.YearsToHours(ctx.Random.Range(cfg.MinAgeYears, cfg.MaxAgeYears));
        var home = HouseChoice.ForNewcomer(ctx.State, HouseChoice.Occupancy(ctx.State));
        var edge = new TilePos(ctx.Random.Chance(0.5) ? 0 : ctx.Layout.Width - 1, ctx.Random.NextInt(ctx.Layout.Height));
        var wanderer = ctx.Factory.CreateFounder(ctx.State, sex, ageHours, home?.Id ?? 0, edge);
        wanderer.HomeId = home?.Id;
        ctx.AddVillager(wanderer);
        ctx.Publish(new VillagerArrived(ctx.Tick, wanderer.Id));
    }
}
