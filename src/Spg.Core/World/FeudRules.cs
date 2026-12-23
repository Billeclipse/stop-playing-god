using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Model;
using Spg.Core.Text;

namespace Spg.Core.World;

/// <summary>
/// When grudges make a feud (docs/design-v0.3.md §B5 #4). The two families are the close kin of a grudge's holder and of
/// its target, each including that person; whoever is kin to both counts for neither. Enough grudges between them, in
/// either direction, are a feud. Side-effect free but for <see cref="AnnounceNew"/>.
/// </summary>
public static class FeudRules
{
    /// <summary>A grudge with both its people found.</summary>
    public readonly record struct Held(Villager Holder, Villager Target, Tie Tie);

    /// <summary>1 for the family of <paramref name="a"/>, −1 for that of <paramref name="b"/>, 0 for neither or both.</summary>
    public static int SideOf(Villager v, Villager a, Villager b)
    {
        var withA = v == a || FamilyRules.AreKin(v, a);
        var withB = v == b || FamilyRules.AreKin(v, b);
        return withA == withB ? 0 : withA ? 1 : -1;
    }

    /// <summary>Every feud in town, found from its earliest grudge on; a grudge belongs to the first feud that claims it.</summary>
    public static List<List<Held>> All(SimContext ctx) => Find(ctx, onlyFirst: false);

    public static bool Any(SimContext ctx) => Find(ctx, onlyFirst: true).Count > 0;

    /// <summary>The morning after: announces every feud that one of the last day's grudges completed.</summary>
    public static void AnnounceNew(SimContext ctx)
    {
        var fresh = Grudges(ctx).FindAll(g => g.Tie.SinceTick >= ctx.Tick - ctx.Clock.TicksPerDay && g.Tie.SinceTick < ctx.Tick);
        if (fresh.Count == 0)
        {
            return;
        }

        var families = new Families(ctx);
        var min = ctx.Config.Ties.FeudMinGrudges;
        foreach (var g in fresh)
        {
            if (Crossed(ctx, families, g.Holder, g.Target) is var crossed && crossed.Count >= min && crossed[min - 1] == g)
            {
                var (a, b) = Names(ctx, g.Holder, g.Target);
                ctx.Publish(new FeudBegan(ctx.Tick, g.Holder.Id, g.Target.Id, a, b));
            }
        }
    }

    /// <summary>What the two families are called: by surname, or by who stands for them when the surnames match.</summary>
    public static (string A, string B) Names(SimContext ctx, Villager a, Villager b)
    {
        var cfg = ctx.Config.Demands.Feud;
        return a.FamilyName == b.FamilyName
            ? (ReasonText.Format(cfg.KinName, ("name", a.FullName)), ReasonText.Format(cfg.KinName, ("name", b.FullName)))
            : (ReasonText.Format(cfg.FamilyName, ("surnames", Surnames.Plural(a.FamilyName))), ReasonText.Format(cfg.FamilyName, ("surnames", Surnames.Plural(b.FamilyName))));
    }

    /// <summary>The grudges between the families of <paramref name="a"/> and <paramref name="b"/>, earliest first.</summary>
    public static List<Held> Crossed(SimContext ctx, Families families, Villager a, Villager b)
    {
        var crossed = new List<Held>();
        var (familyA, familyB) = (families.Of(a), families.Of(b));
        foreach (var v in familyA)
        {
            if (!familyB.Contains(v))
            {
                AddGrudges(ctx, v, crossed, target => familyB.Contains(target) && !familyA.Contains(target));
            }
        }

        foreach (var v in familyB)
        {
            if (!familyA.Contains(v))
            {
                AddGrudges(ctx, v, crossed, target => familyA.Contains(target) && !familyB.Contains(target));
            }
        }

        crossed.Sort(EarliestFirst);
        return crossed;
    }

    /// <summary>Every grudge in town, earliest first (then by holder and target id).</summary>
    public static List<Held> Grudges(SimContext ctx)
    {
        var grudges = new List<Held>();
        foreach (var v in ctx.State.Villagers)
        {
            AddGrudges(ctx, v, grudges, _ => true);
        }

        grudges.Sort(EarliestFirst);
        return grudges;
    }

    /// <summary>Orders grudges by date, then by holder and target id.</summary>
    public static int EarliestFirst(Held x, Held y) =>
        (x.Tie.SinceTick, x.Holder.Id, x.Target.Id).CompareTo((y.Tie.SinceTick, y.Holder.Id, y.Target.Id));

    private static void AddGrudges(SimContext ctx, Villager v, List<Held> grudges, Predicate<Villager> against)
    {
        foreach (var t in v.Ties)
        {
            if (t.Kind == TieKind.Grudge && v.PendingDeath is null && ctx.FindVillager(t.OtherId) is { PendingDeath: null } target && against(target))
            {
                grudges.Add(new Held(v, target, t));
            }
        }
    }

    private static List<List<Held>> Find(SimContext ctx, bool onlyFirst)
    {
        var grudges = Grudges(ctx);
        var families = new Families(ctx);
        var claimed = new HashSet<(int Holder, int Target)>();
        var feuds = new List<List<Held>>();
        foreach (var g in grudges)
        {
            if (claimed.Contains((g.Holder.Id, g.Target.Id)))
            {
                continue;
            }

            var crossed = Crossed(ctx, families, g.Holder, g.Target);
            if (crossed.Count < ctx.Config.Ties.FeudMinGrudges)
            {
                continue;
            }

            // The grudge that found the feud comes first: its two people stand for the families.
            crossed.Remove(g);
            crossed.Insert(0, g);
            feuds.Add(crossed);
            if (onlyFirst)
            {
                break;
            }

            foreach (var c in crossed)
            {
                claimed.Add((c.Holder.Id, c.Target.Id));
            }
        }

        return feuds;
    }
}
