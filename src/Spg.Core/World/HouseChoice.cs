using Spg.Core.Model;

namespace Spg.Core.World;

/// <summary>
/// Picks a house for people who need one. Capacity is the rule for choosing: nobody is sent into a house that would
/// end up over capacity while one with room exists. It stays soft only for births and for people who would
/// otherwise have no roof at all.
/// </summary>
public static class HouseChoice
{
    /// <summary>Residents per house id, counted now (not from the tick's census, which may be stale mid-tick).</summary>
    public static Dictionary<int, int> Occupancy(TownState state)
    {
        var occupancy = state.Houses.ToDictionary(h => h.Id, _ => 0);
        foreach (var v in state.Villagers)
        {
            if (v.HomeId is { } id && occupancy.ContainsKey(id))
            {
                occupancy[id]++;
            }
        }

        return occupancy;
    }

    /// <summary>The least crowded house (other than <paramref name="except"/>) that fits <paramref name="people"/> more; null if none does.</summary>
    public static House? LeastCrowdedWithRoom(TownState state, IReadOnlyDictionary<int, int> occupancy, int people, int? except = null) =>
        state.Houses
            .Where(h => h.Id != except && occupancy[h.Id] + people <= h.Capacity)
            .OrderBy(h => occupancy[h.Id])
            .ThenBy(h => h.Id)
            .FirstOrDefault();

    /// <summary>
    /// Where a child moving on their own may go: a parent's house with room (mother's first), else the least crowded
    /// house with room that already has people in it – never an empty house. Null if there is no such house.
    /// </summary>
    public static House? ForLoneChild(SimContext ctx, Villager child, IReadOnlyDictionary<int, int> occupancy, int? except = null)
    {
        foreach (var parentId in new[] { child.MotherId, child.FatherId })
        {
            var home = ctx.FindHouse(ctx.FindVillager(parentId)?.HomeId);
            if (home is not null && home.Id != except && occupancy[home.Id] + 1 <= home.Capacity)
            {
                return home;
            }
        }

        return ctx.State.Houses
            .Where(h => h.Id != except && occupancy[h.Id] > 0 && occupancy[h.Id] + 1 <= h.Capacity)
            .OrderBy(h => occupancy[h.Id])
            .ThenBy(h => h.Id)
            .FirstOrDefault();
    }

    /// <summary>
    /// A roof for a homeless child: a parent's house (even a full one – a roof matters more than room), else
    /// <see cref="ForLoneChild"/>, else the least crowded house with people in it; an empty house only if every
    /// house is empty.
    /// </summary>
    public static House? ForHomelessChild(SimContext ctx, Villager child, IReadOnlyDictionary<int, int> occupancy)
    {
        foreach (var parentId in new[] { child.MotherId, child.FatherId })
        {
            if (ctx.FindHouse(ctx.FindVillager(parentId)?.HomeId) is { } home)
            {
                return home;
            }
        }

        return ForLoneChild(ctx, child, occupancy) ??
               ctx.State.Houses.Where(h => occupancy[h.Id] > 0).OrderBy(h => occupancy[h.Id]).ThenBy(h => h.Id).FirstOrDefault() ??
               ForNewcomer(ctx.State, occupancy);
    }

    /// <summary>A house for someone arriving or left without a roof: one with room if possible, else the least crowded.</summary>
    public static House? ForNewcomer(TownState state, IReadOnlyDictionary<int, int> occupancy) =>
        LeastCrowdedWithRoom(state, occupancy, 1) ??
        state.Houses.OrderBy(h => occupancy[h.Id]).ThenBy(h => h.Id).FirstOrDefault();
}
