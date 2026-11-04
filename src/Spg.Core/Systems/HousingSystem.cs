using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.World;

namespace Spg.Core.Systems;

/// <summary>
/// Social structure: singles pair up once a day, wanderers arrive when someone has nobody to pair with,
/// and families move out of crowded houses into empty ones.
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

        FillEmptyHouses(ctx);
        HouseHomeless(ctx);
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
        var cfg = ctx.Config.Immigration;
        if (lonely == 0 || ctx.State.Villagers.Count >= cfg.MaxPopulation || !ctx.Random.Chance(cfg.DailyChance))
        {
            return;
        }

        // Come as the sex that is most needed.
        var singlesWomen = women.Count(w => w.PartnerId is null);
        var sex = singlesWomen > men.Count ? Sex.Male : singlesWomen < men.Count ? Sex.Female : (ctx.Random.Chance(0.5) ? Sex.Female : Sex.Male);
        var ageHours = ctx.Clock.YearsToHours(ctx.Random.Range(cfg.MinAgeYears, cfg.MaxAgeYears));
        var home = LeastCrowdedHouse(ctx);
        var edge = new TilePos(ctx.Random.Chance(0.5) ? 0 : ctx.Layout.Width - 1, ctx.Random.NextInt(ctx.Layout.Height));
        var wanderer = ctx.Factory.CreateFounder(ctx.State, sex, ageHours, home?.Id ?? 0, edge);
        wanderer.HomeId = home?.Id;
        ctx.AddVillager(wanderer);
        ctx.Publish(new VillagerArrived(ctx.Tick, wanderer.Id));
    }

    private static void FillEmptyHouses(SimContext ctx)
    {
        var occupancy = Occupancy(ctx);
        foreach (var house in ctx.State.Houses)
        {
            if (occupancy[house.Id] > 0)
            {
                continue;
            }

            var source = ctx.State.Houses
                .Where(h => h.Id != house.Id)
                .OrderByDescending(h => occupancy[h.Id])
                .ThenBy(h => h.Id)
                .FirstOrDefault();
            if (source is null || occupancy[source.Id] <= 1)
            {
                continue;
            }

            var movers = PickMovers(ctx, source.Id);
            foreach (var mover in movers)
            {
                mover.HomeId = house.Id;
            }

            occupancy[source.Id] -= movers.Count;
            occupancy[house.Id] += movers.Count;
        }
    }

    /// <summary>The youngest couple moves out with their children if there are several couples; else the youngest adult.</summary>
    private static List<Villager> PickMovers(SimContext ctx, int houseId)
    {
        var residents = ctx.State.Villagers.Where(v => v.HomeId == houseId).ToList();
        var mothers = residents
            .Where(v => v.Sex == Sex.Female && v.PartnerId is not null && residents.Exists(r => r.Id == v.PartnerId))
            .OrderBy(v => v.AgeHours)
            .ThenBy(v => v.Id)
            .ToList();

        if (mothers.Count >= 2)
        {
            var mother = mothers[0];
            return residents
                .Where(r => r.Id == mother.Id || r.Id == mother.PartnerId || (r.MotherId == mother.Id && r.Stage == LifeStage.Child))
                .ToList();
        }

        var adult = residents
            .Where(r => r.Stage == LifeStage.Adult && r.PartnerId is null)
            .OrderBy(r => r.AgeHours)
            .ThenBy(r => r.Id)
            .FirstOrDefault();
        return adult is null ? new List<Villager>() : new List<Villager> { adult };
    }

    private static void HouseHomeless(SimContext ctx)
    {
        foreach (var v in ctx.State.Villagers)
        {
            if (ctx.FindHouse(v.HomeId) is null)
            {
                v.HomeId = LeastCrowdedHouse(ctx)?.Id;
            }
        }
    }

    private static House? LeastCrowdedHouse(SimContext ctx)
    {
        if (ctx.State.Houses.Count == 0)
        {
            return null;
        }

        var occupancy = Occupancy(ctx);
        return ctx.State.Houses.OrderBy(h => occupancy[h.Id]).ThenBy(h => h.Id).First();
    }

    private static Dictionary<int, int> Occupancy(SimContext ctx)
    {
        var occupancy = ctx.State.Houses.ToDictionary(h => h.Id, _ => 0);
        foreach (var v in ctx.State.Villagers)
        {
            if (v.HomeId is { } id && occupancy.ContainsKey(id))
            {
                occupancy[id]++;
            }
        }

        return occupancy;
    }
}
