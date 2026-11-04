using Spg.Core.Model;
using Spg.Core.World;

namespace Spg.Core.Systems;

/// <summary>
/// Moves people between houses. Once a day, every house over capacity sends households (couples first, families
/// together, the head family stays; only a family too big for any house splits, children first) to the least crowded
/// house that has room for them, and empty houses take a household from the most crowded house. Whoever is still
/// above capacity afterwards is the town's <see cref="TownState.HousingShortage"/>. Every hour, anyone without a home
/// is given one.
/// </summary>
public sealed class RehousingSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        if (ctx.Clock.IsStartOfDay(ctx.Tick))
        {
            var occupancy = HouseChoice.Occupancy(ctx.State);
            RelieveOvercrowding(ctx, occupancy);
            FillEmptyHouses(ctx, occupancy);
            ctx.State.HousingShortage = ctx.State.Houses.Sum(h => Math.Max(0, occupancy[h.Id] - h.Capacity));
        }

        HouseHomeless(ctx);
    }

    private static void RelieveOvercrowding(SimContext ctx, Dictionary<int, int> occupancy)
    {
        var crowded = ctx.State.Houses
            .Where(h => occupancy[h.Id] > h.Capacity)
            .OrderByDescending(h => occupancy[h.Id] - h.Capacity)
            .ThenBy(h => h.Id)
            .ToList();
        foreach (var house in crowded)
        {
            // Each move takes people out and never puts a target over capacity, so this ends.
            while (occupancy[house.Id] > house.Capacity && TryMoveOne(ctx, house, occupancy, target: null))
            {
            }
        }
    }

    private static void FillEmptyHouses(SimContext ctx, Dictionary<int, int> occupancy)
    {
        foreach (var empty in ctx.State.Houses.Where(h => occupancy[h.Id] == 0).ToList())
        {
            var sources = ctx.State.Houses
                .Where(h => h.Id != empty.Id && occupancy[h.Id] > 1)
                .OrderByDescending(h => occupancy[h.Id])
                .ThenBy(h => h.Id);
            foreach (var source in sources)
            {
                if (TryMoveOne(ctx, source, occupancy, empty))
                {
                    break;
                }
            }
        }
    }

    /// <summary>Moves the first movable household of <paramref name="from"/> that fits (into <paramref name="target"/>, or the least crowded house with room).</summary>
    private static bool TryMoveOne(SimContext ctx, House from, Dictionary<int, int> occupancy, House? target)
    {
        var residents = ctx.State.Villagers.Where(v => v.HomeId == from.Id).ToList();
        foreach (var household in Households.Movable(ctx, residents, from.Capacity))
        {
            var size = household.Members.Count;
            var to = target is null
                ? HouseChoice.LeastCrowdedWithRoom(ctx.State, occupancy, size, except: from.Id)
                : occupancy[target.Id] + size <= target.Capacity ? target : null;
            if (to is null)
            {
                continue;
            }

            foreach (var member in household.Members)
            {
                member.HomeId = to.Id;
            }

            occupancy[from.Id] -= size;
            occupancy[to.Id] += size;
            return true;
        }

        return false;
    }

    private static void HouseHomeless(SimContext ctx)
    {
        Dictionary<int, int>? occupancy = null;
        foreach (var v in ctx.State.Villagers)
        {
            if (ctx.FindHouse(v.HomeId) is not null)
            {
                continue;
            }

            occupancy ??= HouseChoice.Occupancy(ctx.State);
            var home = HouseChoice.ForNewcomer(ctx.State, occupancy);
            v.HomeId = home?.Id;
            if (home is not null)
            {
                occupancy[home.Id]++;
            }
        }
    }
}
