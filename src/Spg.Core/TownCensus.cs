using Spg.Core.Model;

namespace Spg.Core;

/// <summary>
/// Derived numbers about the town (occupancy, crowding…) computed once per tick so every system sees the same
/// snapshot and nobody re-scans the villager list for the same answer.
/// </summary>
public sealed class TownCensus
{
    private readonly Dictionary<int, int> _occupancy = new();
    private readonly List<double> _hungers = new();

    public int Population { get; private set; }

    public int Houses { get; private set; }

    public int Homeless { get; private set; }

    /// <summary>People per finished house (population if there are no houses).</summary>
    public double PeoplePerHouse { get; private set; }

    /// <summary>
    /// How many people the average villager shares a house with (themselves included): occupancy weighted by
    /// residents. Equals <see cref="PeoplePerHouse"/> when houses are evenly filled and is higher when some are
    /// jammed, so crowding measures what people live in, not the town average. Population if there are no houses.
    /// </summary>
    public double OccupancyPerResident { get; private set; }

    public double FoodPerCapita { get; private set; }

    public double AverageHappiness { get; private set; }

    public double AverageHunger { get; private set; }

    public double AverageFaith { get; private set; }

    public int Occupancy(int houseId) => _occupancy.GetValueOrDefault(houseId);

    /// <summary>Share of villagers whose hunger is at least <paramref name="level"/>.</summary>
    public double ShareAtOrAboveHunger(double level)
    {
        if (_hungers.Count == 0)
        {
            return 0;
        }

        var count = 0;
        foreach (var h in _hungers)
        {
            if (h >= level)
            {
                count++;
            }
        }

        return (double)count / _hungers.Count;
    }

    /// <summary>Recomputes everything from <paramref name="state"/>.</summary>
    public void Refresh(TownState state)
    {
        _occupancy.Clear();
        _hungers.Clear();
        foreach (var house in state.Houses)
        {
            _occupancy[house.Id] = 0;
        }

        var homeless = 0;
        double happiness = 0, hunger = 0, faith = 0;
        foreach (var v in state.Villagers)
        {
            if (v.HomeId is { } home && _occupancy.TryGetValue(home, out var count))
            {
                _occupancy[home] = count + 1;
            }
            else
            {
                homeless++;
            }

            happiness += v.Needs.Happiness;
            hunger += v.Needs.Hunger;
            _hungers.Add(v.Needs.Hunger);
            faith += v.Traits.Faith;
        }

        long occupancySquares = 0;
        var housed = 0;
        foreach (var house in state.Houses)
        {
            var occupancy = _occupancy[house.Id];
            occupancySquares += (long)occupancy * occupancy;
            housed += occupancy;
        }

        Population = state.Villagers.Count;
        Houses = state.Houses.Count;
        OccupancyPerResident = Houses == 0 ? Population : housed == 0 ? 0 : (double)occupancySquares / housed;
        Homeless = homeless;
        PeoplePerHouse = Houses == 0 ? Population : (double)Population / Houses;
        FoodPerCapita = Population == 0 ? state.Food : state.Food / Population;
        AverageHappiness = Population == 0 ? 0 : happiness / Population;
        AverageHunger = Population == 0 ? 0 : hunger / Population;
        AverageFaith = Population == 0 ? 0 : faith / Population;
    }
}
