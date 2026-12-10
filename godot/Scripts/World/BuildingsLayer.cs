using Godot;
using Spg.Core;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Houses, building sites, ruins, the temple and the stockpile as catalog sprites, one <see cref="BuildingRow"/> per base
/// line inside the y-sorted world node so they sort with people and trees (D92). Rebuilt from Core state after ticks
/// and redrawn only when what it shows changed (a house built, crowding, lights at dusk, a site's stage, the food level)
/// – never per frame. Houses are 2 × 2 tiles with the plot as the door tile (<see cref="TileMapping.HouseFootprint"/>);
/// crowded houses redden; the resident counts are <see cref="MapBadges"/>' (crisp text). Burned plots come from
/// <c>HouseBurned</c> events: Core keeps no ruins in its state, so after a save/load they are gone; <see cref="FxLayer"/>
/// reads <see cref="Ruins"/> so its fire lasts exactly as long as a house shows burning (D93). Lit windows are drawn
/// with <see cref="WindowGlow"/> (the inverse of the night tint) so they glow at night instead of darkening, and in a
/// lost town (Core's <c>IsLost</c>) empty houses stand dark and abandoned. This node itself draws only what lies flat
/// on the ground (free-plot outlines).
/// </summary>
public sealed partial class BuildingsLayer : Node2D
{
    /// <summary>In-game hours a house shows as burning before it is a ruin (FxLayer's flames last exactly this long).</summary>
    public const int BurningHours = 8;

    private readonly List<PlacedSprite> _placed = new();
    private readonly List<HouseBadge> _badges = new();
    private readonly Dictionary<float, BuildingRow> _rows = new();
    private readonly List<Rect2> _freePlots = new();
    private readonly HashSet<TilePos> _usedPlots = new();
    private readonly Dictionary<int, int> _occupancy = new();
    private readonly Dictionary<TilePos, long> _ruins = new();
    private readonly List<TilePos> _rebuilt = new();
    private readonly List<(TilePos Plot, long Tick)> _ruinList = new();
    private readonly Dictionary<int, Vector2> _roofTops = new();
    private readonly Comparison<PlacedSprite> _byBase = (a, b) => a.BaseY != b.BaseY ? a.BaseY.CompareTo(b.BaseY) : a.Order.CompareTo(b.Order);
    private TileMapping _map = new(32);
    private SpriteCatalog _catalog = null!;
    private SpriteSet _roof = null!;
    private SpriteSet _walls = null!;
    private SpriteSet _window = null!;
    private SpriteSet _burned = null!;
    private SpriteSet _temple = null!;
    private IReadOnlyList<SpriteSet> _sites = [];
    private IReadOnlyList<SpriteSet> _stockpile = [];
    private long _shown = long.MinValue;
    private Node2D? _sorted;

    /// <summary>How many sprites the last rebuild placed (houses count twice: roof and walls).</summary>
    public int SpriteCount => _placed.Count;

    /// <summary>The stockpile level shown (0 … highest stockpile variant).</summary>
    public int StockpileLevel { get; private set; }

    /// <summary>Every occupied house's resident count and capacity, where its badge goes (world pixels).</summary>
    public IReadOnlyList<HouseBadge> HouseBadges => _badges;

    /// <summary>Burned plots not yet built on, and the tick each burned (as of the last <see cref="Sync"/>).</summary>
    public IReadOnlyList<(TilePos Plot, long Tick)> Ruins => _ruinList;

    /// <summary>
    /// Modulate for lit windows: the inverse of the night tint (set by Main each frame), so the window keeps its own warm
    /// colour under <see cref="DayNight"/> instead of being darkened with the walls.
    /// </summary>
    public Color WindowGlow { get; set; } = Colors.White;

    /// <summary>Core says the town is lost: empty houses are drawn abandoned (dark, unlit).</summary>
    public bool Lost { get; set; }

    /// <summary>Houses drawn abandoned at the last rebuild (empty houses of a lost town).</summary>
    public int AbandonedCount { get; private set; }

    /// <summary>The row nodes (one per base line) – the SmokeTest checks they sit in the y-sorted node.</summary>
    public IEnumerable<BuildingRow> Rows => _rows.Values;

    /// <summary>Binds a new world; building rows go into <paramref name="sorted"/> (the y-sorted world node).</summary>
    public void Bind(SpriteCatalog catalog, TileMapping map, Node2D sorted)
    {
        _sorted = sorted;
        _catalog = catalog;
        _map = map;
        _roof = catalog.Get(SpriteKeys.HouseRoof);
        _walls = catalog.Get(SpriteKeys.HouseWalls);
        _window = catalog.Get(SpriteKeys.HouseWindowLit);
        _burned = catalog.Get(SpriteKeys.HouseBurned);
        _temple = catalog.Get(SpriteKeys.Temple);
        _sites = SpriteKeys.HouseSite.Select(catalog.Get).ToArray();
        _stockpile = catalog.Family(SpriteKeys.Stockpile);
        _ruins.Clear();
        _ruinList.Clear();
        _shown = long.MinValue;
    }

    /// <summary>A house burned down on <paramref name="plot"/> at <paramref name="tick"/>: it shows burning, then as a ruin.</summary>
    public void AddRuin(TilePos plot, long tick) => _ruins[plot] = tick;

    /// <summary>The middle of a house's roof ridge (world pixels), where its zZz balloon sits; false if there is no such house.</summary>
    public bool TryHouseTop(int houseId, out Vector2 top) => _roofTops.TryGetValue(houseId, out top);

    /// <summary>Residents per house id, as of the last <see cref="Sync"/>.</summary>
    public int Residents(int houseId) => _occupancy.GetValueOrDefault(houseId);

    /// <summary>Re-reads Core state; queues a redraw only if the picture changed.</summary>
    public void Sync(Simulation sim)
    {
        var state = sim.State;
        _occupancy.Clear();
        foreach (var v in state.Villagers)
        {
            if (v.HomeId is { } id)
            {
                _occupancy[id] = _occupancy.GetValueOrDefault(id) + 1;
            }
        }

        _placed.Clear();
        _badges.Clear();
        _usedPlots.Clear();
        _roofTops.Clear();
        var hour = sim.Clock.HourOfDay(state.Tick);
        var evening = hour >= 19 || hour < 6;
        var signature = new HashCode();
        signature.Add(Lost);
        AbandonedCount = 0;
        if (evening)
        {
            // The glow follows the night tint, which changes through dusk and dawn: quantised so it redraws a few times, not every frame.
            signature.Add(Mathf.RoundToInt(WindowGlow.R * 20));
            signature.Add(Mathf.RoundToInt(WindowGlow.B * 20));
        }

        foreach (var house in state.Houses)
        {
            var residents = _occupancy.GetValueOrDefault(house.Id);
            var crowding = Mathf.Clamp((residents - house.Capacity) / (float)house.Capacity, 0, 1);
            var lit = evening && residents > 0;
            var roof = _catalog.Tint(SpriteKeys.RoofTint, (int)((uint)house.Id * 2654435761u % 1024u));
            var walls = Colors.White.Lerp(_catalog.Tint(SpriteKeys.CrowdedTint), crowding);
            if (Lost && residents == 0)
            {
                roof = walls = _catalog.Tint(SpriteKeys.BurnedTint);
                AbandonedCount++;
            }

            AddHouse(house.Tile, roof, walls, lit);
            _roofTops[house.Id] = _map.HouseTopLeft(house.Tile) + new Vector2(_roof.Size.X / 2 * _map.ArtScale, 2 * _map.ArtScale);
            if (residents > 0)
            {
                _badges.Add(new HouseBadge(_map.HouseTopLeft(house.Tile) + (new Vector2(_roof.Size.X - 3, 3) * _map.ArtScale), residents, house.Capacity));
            }

            _usedPlots.Add(house.Tile);
            signature.Add(house.Id);
            signature.Add(house.Tile);
            signature.Add(residents);
            signature.Add(lit);
        }

        if (state.Construction is { } site)
        {
            var stage = Math.Clamp((int)(site.Progress / sim.Config.Work.HouseCost * _sites.Count), 0, _sites.Count - 1);
            Place(_sites[stage], _map.HouseTopLeft(site.Tile), Colors.White);
            _usedPlots.Add(site.Tile);
            signature.Add(site.Tile);
            signature.Add(stage);
        }

        AddRuins(state.Tick, ref signature);
        AddTemple(sim);
        AddStockpile(sim);
        signature.Add(StockpileLevel);
        AddFreePlots(sim, ref signature);

        var hash = signature.ToHashCode();
        if (hash != _shown)
        {
            _shown = hash;
            _placed.Sort(_byBase);
            FillRows();
            QueueRedraw();
        }
    }

    private void FillRows()
    {
        foreach (var row in _rows.Values)
        {
            row.Begin(_map.ArtScale);
        }

        foreach (var p in _placed)
        {
            if (!_rows.TryGetValue(p.BaseY, out var row))
            {
                // A new base line (a few per world: plot rows, the temple, the stockpile) – then reused.
                row = new BuildingRow { Name = $"Buildings{_rows.Count}", Position = new Vector2(0, p.BaseY) };
                _rows[p.BaseY] = row;
                (_sorted ?? this).AddChild(row);
                row.Begin(_map.ArtScale);
            }

            row.Add(p);
        }

        foreach (var row in _rows.Values)
        {
            row.QueueRedraw();
        }
    }

    public override void _Draw()
    {
        foreach (var plot in _freePlots)
        {
            DrawRect(plot, Palette.FreePlot, filled: false, width: 1);
        }

    }

    private void AddHouse(TilePos plot, Color roof, Color walls, bool lit)
    {
        var topLeft = _map.HouseTopLeft(plot);
        var wallsAt = topLeft + (new Vector2(0, _roof.Size.Y) * _map.ArtScale);
        var baseY = (plot.Y + 1) * _map.TileSize;
        _placed.Add(new PlacedSprite(baseY, _placed.Count, _roof, topLeft, roof));
        _placed.Add(new PlacedSprite(baseY, _placed.Count, _walls, wallsAt, walls));
        if (lit)
        {
            _placed.Add(new PlacedSprite(baseY, _placed.Count, _window, wallsAt, WindowGlow));
        }
    }

    /// <summary>Burning for <see cref="BurningHours"/> after the fire, a ruin after that – until the plot is built on again.</summary>
    private void AddRuins(long tick, ref HashCode signature)
    {
        _rebuilt.Clear();
        _ruinList.Clear();
        foreach (var (plot, fireTick) in _ruins)
        {
            if (_usedPlots.Contains(plot))
            {
                _rebuilt.Add(plot);
                continue;
            }

            _ruinList.Add((plot, fireTick));
            var burning = tick - fireTick < BurningHours;
            if (burning)
            {
                var tint = _catalog.Tint(SpriteKeys.BurningTint);
                AddHouse(plot, tint, tint, lit: false);
            }
            else
            {
                Place(_burned, _map.HouseTopLeft(plot), _catalog.Tint(SpriteKeys.BurnedTint));
            }

            _usedPlots.Add(plot);
            signature.Add(plot);
            signature.Add(burning);
        }

        foreach (var plot in _rebuilt)
        {
            _ruins.Remove(plot);
        }
    }

    /// <summary>The chapel stands on the temple tile's row, three tiles wide with a gravestone either side.</summary>
    private void AddTemple(Simulation sim)
    {
        var temple = sim.Layout.Temple;
        var bottomCentre = new Vector2((temple.X + 0.5f) * _map.TileSize, (temple.Y + 1) * _map.TileSize);
        PlaceBottomCentred(_temple, bottomCentre, Colors.White);
    }

    /// <summary>0 … n crates and barrels by food per head (2 × the town's food target per villager = full).</summary>
    private void AddStockpile(Simulation sim)
    {
        var state = sim.State;
        var perVillager = state.Population == 0 ? 0 : state.Food / state.Population;
        var fill = Math.Clamp(perVillager / (2 * sim.Config.Decision.FoodTargetPerCapita), 0, 1);
        StockpileLevel = (int)Math.Round(fill * (_stockpile.Count - 1));
        var c = sim.Layout.Stockpile;
        PlaceBottomCentred(_stockpile[StockpileLevel], new Vector2((c.X + 0.5f) * _map.TileSize, (c.Y + 1) * _map.TileSize), Colors.White);
    }

    /// <summary>Plots nobody has built on yet, outlined faintly, so the player can watch the valley fill up.</summary>
    private void AddFreePlots(Simulation sim, ref HashCode signature)
    {
        _freePlots.Clear();
        foreach (var plot in sim.Layout.HousePlots)
        {
            if (!_usedPlots.Contains(plot))
            {
                var size = new Vector2(2, 2) * _map.TileSize;
                _freePlots.Add(new Rect2(_map.HouseTopLeft(plot), size).Grow(-_map.TileSize * 0.2f));
                signature.Add(plot);
            }
        }
    }

    private void Place(SpriteSet sprite, Vector2 topLeft, Color modulate) =>
        _placed.Add(new PlacedSprite(topLeft.Y + (sprite.Size.Y * _map.ArtScale), _placed.Count, sprite, topLeft, modulate));

    private void PlaceBottomCentred(SpriteSet sprite, Vector2 bottomCentre, Color modulate) =>
        Place(sprite, bottomCentre - (new Vector2(sprite.Size.X / 2, sprite.Size.Y) * _map.ArtScale), modulate);
}
