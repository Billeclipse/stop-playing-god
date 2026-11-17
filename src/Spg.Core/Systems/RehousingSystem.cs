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
            ctx.State.HousingShortage = Shortage(ctx, occupancy);
        }

        HouseHomeless(ctx);
    }

    /// <summary>
    /// Moves <paramref name="villager"/>'s whole household (partner, the children who follow them) into
    /// <paramref name="house"/> at once, whatever its size: a house raised for someone is theirs, and a family stays
    /// together. If they are more than it holds, the next morning's rehousing deals with it like any crowded house.
    /// </summary>
    internal static void MoveHousehold(SimContext ctx, Villager villager, House house)
    {
        var home = villager.HomeId;
        var residents = home is null
            ? (IReadOnlyList<Villager>)[villager]
            : ctx.State.Villagers.Where(v => v.HomeId == home).ToList();
        foreach (var member in Households.Of(ctx, residents, villager).Members)
        {
            member.HomeId = house.Id;
        }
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
            var to = Households.IsLoneChild(ctx, household)
                ? LoneChildTarget(ctx, household.Members[0], from, occupancy, target)
                : target is null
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

    /// <summary>
    /// People still above capacity whom a new, empty house would take: per crowded house, the overflow up to the size
    /// of its movable households that aren't a lone child. Children who may not live alone don't call builders.
    /// </summary>
    private static int Shortage(SimContext ctx, Dictionary<int, int> occupancy)
    {
        var shortage = 0;
        foreach (var house in ctx.State.Houses)
        {
            var over = occupancy[house.Id] - house.Capacity;
            if (over <= 0)
            {
                continue;
            }

            var residents = ctx.State.Villagers.Where(v => v.HomeId == house.Id).ToList();
            var placeable = Households.Movable(ctx, residents, house.Capacity)
                .Where(h => !Households.IsLoneChild(ctx, h))
                .Sum(h => h.Members.Count);
            shortage += Math.Min(over, placeable);
        }

        return shortage;
    }

    /// <summary>A child moving alone goes to a parent or to people, never into an empty house (<paramref name="target"/> included).</summary>
    private static House? LoneChildTarget(SimContext ctx, Villager child, House from, Dictionary<int, int> occupancy, House? target)
    {
        if (target is null)
        {
            return HouseChoice.ForLoneChild(ctx, child, occupancy, except: from.Id);
        }

        return occupancy[target.Id] > 0 && occupancy[target.Id] + 1 <= target.Capacity ? target : null;
    }

    /// <summary>Adults first, so that homeless children can then follow their parents.</summary>
    private static void HouseHomeless(SimContext ctx)
    {
        Dictionary<int, int>? occupancy = null;
        foreach (var children in new[] { false, true })
        {
            foreach (var v in ctx.State.Villagers)
            {
                if (ctx.FindHouse(v.HomeId) is not null || Households.CanLiveAlone(ctx, v) == children)
                {
                    continue;
                }

                occupancy ??= HouseChoice.Occupancy(ctx.State);
                var home = children ? HouseChoice.ForHomelessChild(ctx, v, occupancy) : HouseChoice.ForNewcomer(ctx.State, occupancy);
                v.HomeId = home?.Id;
                if (home is not null)
                {
                    occupancy[home.Id]++;
                }
            }
        }
    }
}
