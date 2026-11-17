using Spg.Core.Model;

namespace Spg.Core.World;

/// <summary>
/// Splits the residents of one house into <see cref="Household"/>s and says which of them may move out, in which
/// order. Side-effect free, so the rehousing rule ("families together, couples first, the head family stays") lives
/// in one testable place.
/// </summary>
public static class Households
{
    /// <summary>
    /// True if <paramref name="v"/> can head a household: partnered, or at least
    /// <c>housing.moveOutAloneAgeYears</c> old. Younger villagers move with a parent.
    /// </summary>
    public static bool CanLiveAlone(SimContext ctx, Villager v) =>
        v.PartnerId is not null || ctx.YearsOld(v) >= ctx.Config.Housing.MoveOutAloneAgeYears;

    /// <summary>
    /// The households of <paramref name="residents"/> that may move out, in moving order: couples first (youngest
    /// woman first), then independent adults (youngest first). The head household – the oldest couple, or the oldest
    /// independent adult if there is no couple – keeps the house and is never listed. Then children whose parents
    /// don't live here (e.g. sent next door earlier), one by one, oldest first. Last come the children of any household
    /// bigger than <paramref name="capacity"/>, one by one and oldest first: a family that fits in no house has to split.
    /// </summary>
    public static List<Household> Movable(SimContext ctx, IReadOnlyList<Villager> residents, int capacity)
    {
        var (couples, singles, lodgers) = Group(ctx, residents);

        var overflow = couples.Concat(singles)
            .Where(h => h.Members.Count > capacity)
            .SelectMany(h => h.Members.Where(m => !CanLiveAlone(ctx, m)))
            .OrderByDescending(m => m.AgeHours)
            .ThenBy(m => m.Id)
            .Select(m => new Household([m], IsCouple: false))
            .ToList();

        // The head household is the oldest couple, else the oldest single adult: it is last in its list.
        if (couples.Count > 0)
        {
            couples.RemoveAt(couples.Count - 1);
        }
        else if (singles.Count > 0)
        {
            singles.RemoveAt(singles.Count - 1);
        }

        couples.AddRange(singles);
        couples.AddRange(lodgers);
        couples.AddRange(overflow);
        return couples;
    }

    /// <summary>
    /// The household <paramref name="member"/> belongs to among <paramref name="residents"/> of one house – the head
    /// household included: their partner and the children who follow them, or the couple or adult they follow.
    /// </summary>
    public static Household Of(SimContext ctx, IReadOnlyList<Villager> residents, Villager member)
    {
        var (couples, singles, lodgers) = Group(ctx, residents);
        return couples.Concat(singles).Concat(lodgers).FirstOrDefault(h => h.Members.Contains(member))
               ?? new Household([member], IsCouple: false);
    }

    /// <summary>True for a household that is one child who can't live alone (a lodger or a split-off child).</summary>
    public static bool IsLoneChild(SimContext ctx, Household household) =>
        household.Members.Count == 1 && !CanLiveAlone(ctx, household.Members[0]);

    /// <summary>
    /// Every resident in exactly one household: couples (youngest woman first) with their dependent children, then
    /// independent adults (youngest first) with theirs, then children whose parents don't live here (oldest first).
    /// </summary>
    private static (List<Household> Couples, List<Household> Singles, List<Household> Lodgers) Group(SimContext ctx, IReadOnlyList<Villager> residents)
    {
        var assigned = new HashSet<int>();
        var couples = new List<Household>();
        var womenInCouples = residents
            .Where(v => v.Sex == Sex.Female && v.PartnerId is { } p && residents.Any(r => r.Id == p))
            .OrderBy(v => v.AgeHours)
            .ThenBy(v => v.Id);
        foreach (var woman in womenInCouples)
        {
            var man = residents.First(r => r.Id == woman.PartnerId);
            var members = new List<Villager> { woman, man };
            assigned.Add(woman.Id);
            assigned.Add(man.Id);
            AddDependents(ctx, residents, members, assigned);
            couples.Add(new Household(members, IsCouple: true));
        }

        var singles = new List<Household>();
        var independents = residents
            .Where(v => !assigned.Contains(v.Id) && CanLiveAlone(ctx, v))
            .OrderBy(v => v.AgeHours)
            .ThenBy(v => v.Id)
            .ToList();
        foreach (var adult in independents)
        {
            var members = new List<Villager> { adult };
            assigned.Add(adult.Id);
            AddDependents(ctx, residents, members, assigned);
            singles.Add(new Household(members, IsCouple: false));
        }

        var lodgers = residents
            .Where(v => !assigned.Contains(v.Id))
            .OrderByDescending(v => v.AgeHours)
            .ThenBy(v => v.Id)
            .Select(v => new Household([v], IsCouple: false))
            .ToList();

        return (couples, singles, lodgers);
    }

    private static void AddDependents(SimContext ctx, IReadOnlyList<Villager> residents, List<Villager> members, HashSet<int> assigned)
    {
        // Parents are members[0] (and members[1] for a couple); only their own children who can't live alone follow.
        var parents = members.Select(m => m.Id).ToHashSet();
        foreach (var r in residents)
        {
            if (!assigned.Contains(r.Id) && !CanLiveAlone(ctx, r) &&
                ((r.MotherId is { } mother && parents.Contains(mother)) || (r.FatherId is { } father && parents.Contains(father))))
            {
                members.Add(r);
                assigned.Add(r.Id);
            }
        }
    }
}
