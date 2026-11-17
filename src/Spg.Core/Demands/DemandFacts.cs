using Spg.Core.Model;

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
    /// Law breaks "this year". For a villager on trial this is the count when they were accused plus any break since,
    /// so it can only grow during the countdown; for anyone else it is the breaks in the last year.
    /// </summary>
    public static int BreaksThisYear(SimContext ctx, Villager villager)
    {
        if (ctx.State.Demands.Find<Trial>(OpenTrialId(ctx, villager)) is { } trial)
        {
            return TrialBreaks(trial, villager);
        }

        var since = ctx.Tick - ctx.Clock.TicksPerYear;
        var count = 0;
        foreach (var t in villager.RecentBreakTicks)
        {
            count += t > since ? 1 : 0;
        }

        return count;
    }

    /// <summary>The breaks a trial is judged on: those at the accusation plus those during the countdown.</summary>
    public static int TrialBreaks(Trial trial, Villager culprit)
    {
        var count = trial.BreaksAtRaise;
        foreach (var t in culprit.RecentBreakTicks)
        {
            count += t > trial.RaisedTick ? 1 : 0;
        }

        return count;
    }

    /// <summary>Whether the villager's last break was made hungry; null if they never broke a law.</summary>
    public static bool? LastBreakMadeHungry(SimContext ctx, Villager villager) =>
        villager.LastBreakHunger is { } hunger ? hunger >= ctx.Config.Demands.Trial.MadeHungryMinHunger : null;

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

    private static int OpenTrialId(SimContext ctx, Villager villager)
    {
        foreach (var demand in ctx.State.Demands.Open)
        {
            if (demand is Trial t && t.CulpritId == villager.Id)
            {
                return t.Id;
            }
        }

        return -1;
    }
}
