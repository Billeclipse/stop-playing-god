using Spg.Core.Config;
using Spg.Core.Model;
using Spg.Core.Randomness;

namespace Spg.Core.World;

/// <summary>Builds the opening state of every run: the First Two, partnered, in one house, with a little food.</summary>
public static class TownSetup
{
    /// <summary>Creates a fresh <see cref="TownState"/> for <paramref name="seed"/>.</summary>
    public static TownState CreateInitialState(GameConfig config, IRandom random, long seed)
    {
        var state = new TownState { Seed = seed, Food = config.Start.Food };
        var layout = new TownLayout(config.Layout);
        var factory = new VillagerFactory(config, random);

        var house = new House
        {
            Id = state.NextHouseId++,
            Tile = layout.HousePlot(0),
            Capacity = config.Work.HouseCapacity,
            BuiltAtTick = 0,
        };
        state.Houses.Add(house);

        var age = new Time.AgeScale(config.Aging, new Time.GameClock(config.Time)).HoursLived(config.Start.AgeYears);
        var firstWoman = factory.CreateFounder(state, Sex.Female, age, house.Id, house.Tile);
        var firstMan = factory.CreateFounder(state, Sex.Male, age, house.Id, house.Tile);
        firstWoman.PartnerId = firstMan.Id;
        firstMan.PartnerId = firstWoman.Id;
        state.Villagers.Add(firstWoman);
        state.Villagers.Add(firstMan);
        state.Stats.PeakPopulation = 2;
        state.Stats.CouplesFormed = 1;
        return state;
    }
}
