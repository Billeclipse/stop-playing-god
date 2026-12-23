using Spg.Core.Model;
using Spg.Core.World;

namespace Spg.Core.Demands;

/// <summary>
/// The deciding facts of the demand cards (docs/design-v0.2.md §2.5), computed in one place: the rules judge by them
/// and the inspector and HUD show them, so what the god checks is exactly what is judged. The cards themselves never
/// show these – only the claim.
/// </summary>
public static class DemandFacts
{
    /// <summary>People living in <paramref name="villager"/>'s house and how many it holds ("Home: 7 in a house for 5"); null if homeless.</summary>
    public static (int Residents, int Capacity)? Home(SimContext ctx, Villager villager)
    {
        if (ctx.FindHouse(villager.HomeId) is not { } home)
        {
            return null;
        }

        var residents = 0;
        foreach (var v in ctx.State.Villagers)
        {
            residents += v.HomeId == home.Id ? 1 : 0;
        }

        return (residents, home.Capacity);
    }

    /// <summary>
    /// Law breaks "this year". For a villager on trial or confessing this is the count when the card opened; for anyone else
    /// it is the breaks in the last year.
    /// </summary>
    public static int BreaksThisYear(SimContext ctx, Villager villager) => Breaks(ctx, villager, years: 1);

    /// <summary>
    /// Whether a smite now would strike a rule-breaker: a break within <c>divinePower.smiteGuiltYears</c>, counted as the
    /// inspector counts "this year". The board's red dot shows exactly this, so the player can check first (D139). Someone
    /// falsely accused had no break when the trial opened, so they stay innocent while it is open.
    /// </summary>
    public static bool IsGuilty(SimContext ctx, Villager villager) => Breaks(ctx, villager, ctx.Config.DivinePower.SmiteGuiltYears) > 0;

    private static int Breaks(SimContext ctx, Villager villager, double years)
    {
        if (OpenAbout<Trial>(ctx, villager) is { } trial)
        {
            return trial.BreaksAtRaise;
        }

        if (OpenAbout<Confession>(ctx, villager) is { } confession)
        {
            return confession.BreaksAtRaise;
        }

        var since = ctx.Tick - (years * ctx.Clock.TicksPerYear);
        var count = 0;
        foreach (var t in villager.RecentBreakTicks)
        {
            count += t > since ? 1 : 0;
        }

        return count;
    }

    /// <summary>
    /// The breaks the town knows of: for someone on trial also those since the accusation, which their ruling leaves out
    /// but whoever sees them steal does not.
    /// </summary>
    public static int BreaksSoFar(SimContext ctx, Villager culprit)
    {
        var count = BreaksThisYear(ctx, culprit);
        if (OpenAbout<Trial>(ctx, culprit) is not { } trial)
        {
            return count;
        }

        foreach (var t in culprit.RecentBreakTicks)
        {
            count += t > trial.RaisedTick ? 1 : 0;
        }

        return count;
    }

    /// <summary>
    /// Whether the villager's last break was made hungry – for someone on trial, the last before they were accused; for
    /// someone confessing, the theft they confess; null if they never broke a law.
    /// </summary>
    public static bool? LastBreakMadeHungry(SimContext ctx, Villager villager) =>
        OpenAbout<Trial>(ctx, villager) is { } trial ? trial.MadeHungry
        : OpenAbout<Confession>(ctx, villager) is { } confession ? confession.MadeHungry
        : villager.LastBreakHunger is { } hunger ? hunger >= ctx.Config.Demands.Trial.MadeHungryMinHunger : null;

    /// <summary>The petitioner's hunger when they prayed for food, if they have a food prayer open.</summary>
    public static double? PrayedHungry(SimContext ctx, Villager villager)
    {
        foreach (var demand in ctx.State.Demands.Open)
        {
            if (demand is Petition { Kind: PetitionKind.Food } p && p.VillagerId == villager.Id)
            {
                return p.Hunger;
            }
        }

        return null;
    }

    /// <summary>House plots no house or building site stands on.</summary>
    public static int FreePlots(SimContext ctx)
    {
        var taken = 0;
        foreach (var plot in ctx.Layout.HousePlots)
        {
            if (ctx.State.Houses.Exists(h => h.Tile == plot) || ctx.State.Construction?.Tile == plot)
            {
                taken++;
            }
        }

        return ctx.Layout.HousePlots.Count - taken;
    }

    /// <summary>Food in the stockpile for each villager.</summary>
    public static double FoodPerHead(TownState state) => state.Villagers.Count == 0 ? 0 : state.Food / state.Villagers.Count;

    /// <summary>How far a ringleader's defiance has spread: friends who are defiant now, of how many.</summary>
    public static (int Stirred, int Friends) Stirred(SimContext ctx, Villager leader)
    {
        var (stirred, friends) = (0, 0);
        foreach (var friend in Roles.Friends(ctx, leader))
        {
            friends++;
            stirred += Roles.IsStirred(ctx, friend) ? 1 : 0;
        }

        return (stirred, friends);
    }

    /// <summary>The open feud this villager's family is part of, if any.</summary>
    public static Feud? FeudOf(SimContext ctx, Villager villager)
    {
        foreach (var demand in ctx.State.Demands.Open)
        {
            if (demand is Feud f && ctx.FindVillager(f.AId) is { } a && ctx.FindVillager(f.BId) is { } b && FeudRules.SideOf(villager, a, b) != 0)
            {
                return f;
            }
        }

        return null;
    }

    /// <summary>The open demand of kind <typeparamref name="T"/> about this villager, if any.</summary>
    public static T? OpenAbout<T>(SimContext ctx, Villager villager)
        where T : Demand
    {
        foreach (var demand in ctx.State.Demands.Open)
        {
            if (demand is T found && found.SubjectId == villager.Id)
            {
                return found;
            }
        }

        return null;
    }
}
