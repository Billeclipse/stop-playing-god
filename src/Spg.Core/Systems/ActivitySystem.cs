using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;

namespace Spg.Core.Systems;

/// <summary>
/// Carries out what each villager decided (after laws had their say): eating consumes food, gathering adds it,
/// building advances the construction site, socialising lifts mood. Also moves villagers to the tile where
/// that activity happens.
/// </summary>
public sealed class ActivitySystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var work = ctx.Config.Work;
        double h = ctx.HoursPerTick;
        var state = ctx.State;

        var season = ctx.Clock.Season(ctx.Tick, work.HarvestSeasonAmplitude);
        var restDay = state.IsLawActive(RestDayLaw.Key) && ctx.Clock.IsRestDay(ctx.Tick);

        foreach (var v in state.Villagers)
        {
            var n = v.Needs;
            var efficiency = v.Stage switch
            {
                LifeStage.Elder => work.ElderEfficiency,
                LifeStage.Child => work.ChildEfficiency,
                _ => 1.0,
            } * MourningSystem.WorkFactor(ctx, v);
            switch (v.Activity)
            {
                case Activity.Eat:
                    TakeMeal(ctx, v, 1.0);
                    break;
                case Activity.StealFood:
                    TakeMeal(ctx, v, ctx.Config.Laws.StealMealMultiplier);
                    break;
                case Activity.GatherFood:
                    state.Food += work.GatherPerHour * h * efficiency * season;
                    break;
                case Activity.Build:
                    Build(ctx, work.BuildPerHour * h * efficiency);
                    break;
                case Activity.Socialise:
                    var bonus = restDay ? ctx.Config.Laws.RestDayHappinessPerHour : 0;
                    n.Happiness = Math.Min(100, n.Happiness + ((work.SocialiseHappinessPerHour + bonus) * h));
                    break;
                case Activity.Worship:
                    v.Traits.Faith = Math.Min(1, v.Traits.Faith + (ctx.Config.Laws.WorshipFaithGain * h));
                    n.Happiness = Math.Min(100, n.Happiness + (ctx.Config.Laws.WorshipHappiness * h));
                    break;
                case Activity.Reproduce:
                    n.Happiness = Math.Min(100, n.Happiness + work.ReproduceHappiness);
                    break;
            }

            if (v.Activity != v.PreviousActivity)
            {
                v.Tile = LocationFor(ctx, v);
            }
        }
    }

    /// <summary>A meal from the stores, <paramref name="multiplier"/> times the usual size. False if there is not enough left.</summary>
    internal static bool TakeMeal(SimContext ctx, Villager v, double multiplier)
    {
        var work = ctx.Config.Work;
        var cost = work.FoodPerMeal * (v.Stage == LifeStage.Child ? work.ChildMealFactor : 1) * multiplier;
        if (ctx.State.Food < cost)
        {
            return false;
        }

        ctx.State.Food -= cost;
        v.Needs.Hunger = Math.Max(0, v.Needs.Hunger - (work.HungerReliefPerMeal * multiplier));
        v.Needs.Happiness = Math.Min(100, v.Needs.Happiness + work.EatHappiness);
        return true;
    }

    /// <summary>
    /// Puts work into the next house (opening a site on a free plot if needed) and finishes it when done.
    /// Returns the house if this work finished it.
    /// </summary>
    internal static House? Build(SimContext ctx, double amount)
    {
        var state = ctx.State;
        if (state.Construction is null)
        {
            if (ctx.Layout.FreePlot(state) is not { } plot)
            {
                return null;
            }

            state.Construction = new ConstructionSite { Tile = plot };
        }

        state.Construction.Progress += amount;
        if (state.Construction.Progress < ctx.Config.Work.HouseCost)
        {
            return null;
        }

        var house = new House
        {
            Id = state.NextHouseId++,
            Tile = state.Construction.Tile,
            Capacity = ctx.Config.Work.HouseCapacity,
            BuiltAtTick = ctx.Tick,
        };
        state.Houses.Add(house);
        state.Construction = null;
        state.Stats.HousesBuilt++;
        ctx.Publish(new HouseBuilt(ctx.Tick, house.Id, house.Tile));
        return house;
    }

    private static TilePos LocationFor(SimContext ctx, Villager v)
    {
        var layout = ctx.Layout;
        var home = ctx.FindHouse(v.HomeId)?.Tile ?? layout.Plaza;
        return v.Activity switch
        {
            Activity.Sleep or Activity.Reproduce or Activity.Idle => home,
            Activity.Eat or Activity.StealFood => layout.Near(layout.Stockpile, ctx.Random),
            Activity.GatherFood => layout.RandomFieldTile(ctx.Random),
            Activity.Build => ctx.State.Construction?.Tile ?? layout.FreePlot(ctx.State) ?? home,
            Activity.Worship or Activity.Mourn => layout.Near(layout.Temple, ctx.Random),
            Activity.Socialise => layout.Near(layout.Plaza, ctx.Random),
            _ => home,
        };
    }
}
