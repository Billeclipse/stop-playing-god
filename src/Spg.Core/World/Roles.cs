using Spg.Core.Laws;
using Spg.Core.Model;

namespace Spg.Core.World;

/// <summary>
/// What someone is among their friends – a ringleader, a prophet, or just "devout" or "greedy". One definition for the
/// rules, the board's markers and the inspector's words. Side-effect free.
/// </summary>
public static class Roles
{
    /// <summary>An adult who obeys little and has friends to stir. Whoever is inspired leads nobody astray that day.</summary>
    public static bool IsRingleader(SimContext ctx, Villager v)
    {
        var cfg = ctx.Config.Ties.Ringleader;
        return v.Stage == LifeStage.Adult && BreakChanceModel.Obedience(ctx, v) <= cfg.MaxObedience && v.CountTies(TieKind.Friend) >= cfg.MinFriends;
    }

    /// <summary>Can this villager be the town's prophet?</summary>
    public static bool CanBeProphet(SimContext ctx, Villager v)
    {
        var cfg = ctx.Config.Ties.Prophet;
        return v.Stage != LifeStage.Child && v.PendingDeath is null && v.Traits.Faith >= cfg.MinFaith && v.CountTies(TieKind.Friend) >= cfg.MinFriends;
    }

    /// <summary>True while a ringleader's words still work on this villager.</summary>
    public static bool IsStirred(SimContext ctx, Villager v) => ctx.Hour < v.DefiantUntilHour;

    /// <summary>The living friends of <paramref name="v"/>, oldest friendship first.</summary>
    public static IEnumerable<Villager> Friends(SimContext ctx, Villager v)
    {
        foreach (var t in v.Ties)
        {
            if (t.Kind == TieKind.Friend && ctx.FindVillager(t.OtherId) is { PendingDeath: null } friend)
            {
                yield return friend;
            }
        }
    }

    /// <summary>The one word friends would use for them: what they pass on. Null for someone in between.</summary>
    public static string? Word(SimContext ctx, Villager v)
    {
        var ties = ctx.Config.Ties;
        return v.Traits.Obedience <= ties.Ringleader.MaxObedience ? "defiant"
            : v.Traits.Faith >= ties.Prophet.MinFaith ? "devout"
            : v.Traits.Greed > ctx.Config.Laws.GreedStealThreshold ? "greedy"
            : v.Traits.Greed <= ties.Theft.HonestMaxGreed ? "honest"
            : null;
    }
}
