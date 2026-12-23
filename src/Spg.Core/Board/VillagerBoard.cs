using Spg.Core.Config;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.World;

namespace Spg.Core.Board;

/// <summary>
/// Read-only query behind the villager board: one row per villager, sorted, plus the happiness summary. It changes
/// nothing; selecting or smiting someone still goes through the normal selection and commands, so the action log and
/// the Verdict don't know the board exists. Sorting and the "recent" rule live here, not in the presentation.
/// </summary>
public static class VillagerBoard
{
    private static readonly Comparison<VillagerBoardRow> ByLawsBroken = (a, b) =>
    {
        var c = b.LawsBroken.CompareTo(a.LawsBroken);
        if (c != 0)
        {
            return c;
        }

        c = (b.LastLawBrokenTick ?? long.MinValue).CompareTo(a.LastLawBrokenTick ?? long.MinValue);
        return c != 0 ? c : a.Id.CompareTo(b.Id);
    };

    private static readonly Comparison<VillagerBoardRow> ByHappiness = (a, b) =>
    {
        var c = a.Happiness.CompareTo(b.Happiness);
        return c != 0 ? c : a.Id.CompareTo(b.Id);
    };

    private static readonly Comparison<VillagerBoardRow> ByAge = (a, b) =>
    {
        var c = b.AgeYears.CompareTo(a.AgeYears);
        return c != 0 ? c : a.Id.CompareTo(b.Id);
    };

    /// <summary>All villagers as board rows in the given order (a new list).</summary>
    public static List<VillagerBoardRow> Rows(SimContext ctx, VillagerSort sort = VillagerSort.MostLawsBroken)
    {
        var rows = new List<VillagerBoardRow>(ctx.State.Villagers.Count);
        Fill(rows, ctx, sort);
        return rows;
    }

    /// <summary>Like <see cref="Rows"/> but into <paramref name="rows"/> (cleared first), so a host can reuse one list.</summary>
    public static void Fill(List<VillagerBoardRow> rows, SimContext ctx, VillagerSort sort)
    {
        var state = ctx.State;
        rows.Clear();
        foreach (var v in state.Villagers)
        {
            rows.Add(new VillagerBoardRow(
                v.Id,
                v.FullName,
                ctx.YearsOld(v),
                v.Stage,
                v.Needs.Happiness,
                v.LawsBroken,
                v.LawsBrokenKinds,
                v.LastLawBrokenTick,
                RecentBreak.Of(v, ctx.Clock, ctx.Config.DivinePower, state.Tick),
                v.HomeId,
                v.CountTies(TieKind.Friend),
                v.CountTies(TieKind.Grudge),
                Roles.IsRingleader(ctx, v),
                v.Id == state.ProphetId));
        }

        rows.Sort(sort switch
        {
            VillagerSort.LeastHappy => ByHappiness,
            VillagerSort.Oldest => ByAge,
            _ => ByLawsBroken,
        });
    }

    /// <summary>Counts of happy / OK / unhappy villagers.</summary>
    public static HappinessSummary Summary(TownState state, PresentationConfig presentation)
    {
        int happy = 0, ok = 0, unhappy = 0;
        foreach (var v in state.Villagers)
        {
            if (v.Needs.Happiness >= presentation.BoardHappyAtLeast)
            {
                happy++;
            }
            else if (v.Needs.Happiness < presentation.BoardUnhappyBelow)
            {
                unhappy++;
            }
            else
            {
                ok++;
            }
        }

        return new HappinessSummary(happy, ok, unhappy);
    }
}
