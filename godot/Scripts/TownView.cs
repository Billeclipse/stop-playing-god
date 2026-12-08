using Godot;
using Spg.Core;
using Spg.Core.Laws;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// The valley in pixel art (D91): the ground as tile layers built once per world (<see cref="TerrainLayer"/>) and the
/// buildings as catalog sprites (<see cref="BuildingsLayer"/>), both read from Core state and updated after ticks, not
/// per frame. Trees and buildings live in Main's y-sorted world node, with the people (D92). Also answers "which house is here?" (any of its 2 × 2 tiles) and describes whatever is under the mouse
/// for tooltips. Presentation only – no rules.
/// </summary>
public sealed partial class TownView : Node2D
{
    private readonly TerrainLayer _terrain = new() { Name = "Terrain" };
    private readonly BuildingsLayer _buildings = new() { Name = "Buildings" };
    private readonly HashSet<TilePos> _doorsteps = new();
    private Simulation? _sim;
    private TileMapping _map = new(32);
    private int _season = -1;

    public TownView()
    {
        AddChild(_terrain);
        AddChild(_buildings);
    }

    public TerrainLayer Terrain => _terrain;

    public BuildingsLayer Buildings => _buildings;

    /// <summary>The playable valley in world pixels (what the camera frames and clamps to).</summary>
    public Rect2 Valley => _sim is null ? new Rect2() : new Rect2(Vector2.Zero, new Vector2(_sim.Layout.Width, _sim.Layout.Height) * _map.TileSize);

    /// <summary>Builds the valley of a new world.</summary>
    public void Bind(Simulation sim, TileMapping map, long seed, SpriteCatalog catalog, Node2D sorted)
    {
        if (_terrain.Decor.GetParent() != sorted)
        {
            _terrain.Decor.GetParent()?.RemoveChild(_terrain.Decor);
            sorted.AddChild(_terrain.Decor);
        }

        _sim = sim;
        _map = map;
        _season = sim.Clock.SeasonIndex(sim.State.Tick);
        _doorsteps.Clear();
        _terrain.Build(sim.Layout, seed, catalog, map, _season);
        _buildings.Bind(catalog, map, sorted);
        Sync();
    }

    /// <summary>A house burned down (Core event): the plot shows the fire, then a ruin, until it is built on again.</summary>
    public void HouseBurned(TilePos plot, long tick)
    {
        _buildings.AddRuin(plot, tick);
        Sync();
    }

    /// <summary>Catches up with Core after ticks: the season's crops, doorsteps of new houses, the buildings.</summary>
    public void Sync()
    {
        if (_sim is null)
        {
            return;
        }

        var season = _sim.Clock.SeasonIndex(_sim.State.Tick);
        if (season != _season)
        {
            _season = season;
            _terrain.SetSeason(season);
        }

        foreach (var house in _sim.State.Houses)
        {
            if (_doorsteps.Add(house.Tile))
            {
                _terrain.AddDoorstep(house.Tile);
            }
        }

        _buildings.Sync(_sim);
    }

    /// <summary>The id of the house covering the world point (any of its 2 × 2 tiles), or null.</summary>
    public int? HouseAt(Vector2 world)
    {
        if (_sim is null)
        {
            return null;
        }

        return HouseCovering(_map.TileAt(world))?.Id;
    }

    /// <summary>A short description of what is at <paramref name="world"/>, for the hover tooltip (null = nothing).</summary>
    public string? Describe(Vector2 world)
    {
        if (_sim is null)
        {
            return null;
        }

        var state = _sim.State;
        var layout = _sim.Layout;
        var tile = _map.TileAt(world);

        if (HouseCovering(tile) is { } house)
        {
            var residents = _buildings.Residents(house.Id);
            var comfortable = _sim.Config.Needs.ComfortablePeoplePerHouse;
            var feel = residents > house.Capacity ? "over capacity – unhappy, crowding feeds chaos, builders are called"
                : residents > comfortable ? "cramped – residents are a little unhappy"
                : residents == 0 ? "empty" : "comfortable";
            return $"House #{house.Id}\n{residents} {(residents == 1 ? "resident" : "residents")} (room for {house.Capacity}) – {feel}";
        }

        if (state.Construction is { } site && TileMapping.InHouse(site.Tile, tile))
        {
            return $"New house being built\n{site.Progress / _sim.Config.Work.HouseCost:P0} done (builders add work every hour)";
        }

        foreach (var plot in layout.HousePlots)
        {
            if (TileMapping.InHouse(plot, tile))
            {
                var free = layout.HousePlots.Count - state.Houses.Count - (state.Construction is null ? 0 : 1);
                return $"Free plot\nRoom for a house – {free} {(free == 1 ? "plot" : "plots")} left in the valley. When they are gone, people only crowd in.";
            }
        }

        if (Math.Abs(tile.X - layout.Temple.X) <= 1 && tile.Y <= layout.Temple.Y && tile.Y >= layout.Temple.Y - 2)
        {
            var worship = state.IsLawActive(WorshipLaw.Key) ? $"Worship law: everyone attends at {_sim.Config.Laws.WorshipHour:00}:00" : "Worship law not in force";
            return $"Temple\n{worship}. Faith feeds your Divine Power.";
        }

        if (tile.Y == layout.Stockpile.Y && Math.Abs(tile.X - layout.Stockpile.X) <= 1)
        {
            var perVillager = state.Population == 0 ? 0 : state.Food / state.Population;
            return $"Stockpile\n{state.Food:0} food ({perVillager:0.0} per villager). Villagers eat here; it rots a little every day.";
        }

        if (Math.Abs(tile.X - layout.Plaza.X) <= 1 && Math.Abs(tile.Y - layout.Plaza.Y) <= 1)
        {
            return "Plaza\nWhere villagers meet to socialise (and to rest on the rest day).";
        }

        if (layout.IsField(tile) && tile.X >= 0 && tile.Y >= 0 && tile.X < layout.Width && tile.Y < layout.Height)
        {
            var season = _sim.Clock.Season(state.Tick, _sim.Config.Work.HarvestSeasonAmplitude);
            var amplitude = _sim.Config.Work.HarvestSeasonAmplitude;
            var label = season > 1 + (amplitude / 2) ? "good harvest" : season < 1 - (amplitude / 2) ? "lean season" : "ordinary harvest";
            return $"Fields\nHarvest ×{season:0.00} right now ({label}). Gatherers bring food to the stockpile.";
        }

        return null;
    }

    private House? HouseCovering(TilePos tile)
    {
        foreach (var house in _sim!.State.Houses)
        {
            if (TileMapping.InHouse(house.Tile, tile))
            {
                return house;
            }
        }

        return null;
    }
}
