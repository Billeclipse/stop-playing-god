using Spg.Core.Model;

namespace Spg.Core.World;

/// <summary>
/// Everyone's close kin, looked up instead of searched for: the same answer as <see cref="FamilyRules.AreKin"/>, for
/// callers that ask about many people at once. A snapshot – build it, use it, drop it.
/// </summary>
public sealed class Families
{
    private readonly SimContext _ctx;
    private readonly ILookup<int?, Villager> _children;

    public Families(SimContext ctx)
    {
        _ctx = ctx;
        _children = ctx.State.Villagers.SelectMany(v => new[] { (Parent: v.MotherId, Child: v), (Parent: v.FatherId, Child: v) })
            .Where(p => p.Parent is not null).ToLookup(p => p.Parent, p => p.Child);
    }

    /// <summary>This villager and their living close kin, each once.</summary>
    public HashSet<Villager> Of(Villager v)
    {
        var family = new HashSet<Villager> { v };
        family.UnionWith(_children[v.Id]);
        foreach (var parent in (int?[])[v.MotherId, v.FatherId])
        {
            if (parent is not null)
            {
                family.UnionWith(_children[parent]);
            }
        }

        foreach (var id in (int?[])[v.PartnerId, v.MotherId, v.FatherId])
        {
            if (_ctx.FindVillager(id) is { } found)
            {
                family.Add(found);
            }
        }

        return family;
    }
}
