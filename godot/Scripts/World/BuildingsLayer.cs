using Godot;
using Spg.Core;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Houses, building sites, ruins, the temple and the stockpile as catalog sprites, sorted by their base so nearer things
/// overlap farther ones. Rebuilt from Core state after ticks and redrawn only when what it shows changed (a house built,
/// crowding, lights at dusk, a site's stage, the food level) – never per frame. Houses are 2 × 2 tiles with the plot as
/// the door tile (<see cref="TileMapping.HouseFootprint"/>); crowded houses redden and carry the resident count. Burned
/// plots come from <c>HouseBurned</c> events: Core keeps no ruins in its state, so after a save/load they are gone.
/// </summary>
public sealed partial class BuildingsLayer : Node2D
{
    /// <summary>In-game hours a house shows as burning before it is a ruin (the fire effect is FxLayer's).</summary>
    public const int BurningHours = 8;

    private readonly List<Placed> _placed = new();
    private readonly List<(Vector2 At, int Residents)> _badges = new();
    private readonly List<Rect2> _freePlots = new();
    private readonly HashSet<TilePos> _usedPlots = new();
    private readonly Dictionary<int, int> _occupancy = new();
    private readonly Dictionary<TilePos, long> _ruins = new();
    private readonly List<TilePos> _rebuilt = new();
    private readonly Comparison<Placed> _byBase = (a, b) => a.BaseY != b.BaseY ? a.BaseY.CompareTo(b.BaseY) : a.Order.CompareTo(b.Order);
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

    /// <summary>One sprite placed in the world (top-left in world pixels), drawn by <see cref="BaseY"/>, then in the order placed.</summary>
    private readonly record struct Placed(float BaseY, int Order, SpriteSet Sprite, Vector2 TopLeft, Color Modulate);

    /// <summary>How many sprites the last rebuild placed (houses count twice: roof and walls).</summary>
    public int SpriteCount => _placed.Count;

    /// <summary>The stockpile level shown (0 … highest stockpile variant).</summary>
    public int StockpileLevel { get; private set; }

    public void Bind(SpriteCatalog catalog, TileMapping map)
    {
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
        _shown = long.MinValue;
    }

    /// <summary>A house burned down on <paramref name="plot"/> at <paramref name="tick"/>: it shows burning, then as a ruin.</summary>
    public void AddRuin(TilePos plot, long tick) => _ruins[plot] = tick;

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
        var hour = sim.Clock.HourOfDay(state.Tick);
        var evening = hour >= 19 || hour < 6;
        var signature = new HashCode();
        foreach (var house in state.Houses)
        {
            var residents = _occupancy.GetValueOrDefault(house.Id);
            var crowding = Mathf.Clamp((residents - house.Capacity) / (float)house.Capacity, 0, 1);
            var lit = evening && residents > 0;
            AddHouse(house.Tile, _catalog.Tint(SpriteKeys.RoofTint, (int)((uint)house.Id * 2654435761u % 1024u)),
                Colors.White.Lerp(_catalog.Tint(SpriteKeys.CrowdedTint), crowding), lit);
            if (residents > house.Capacity)
            {
                _badges.Add((_map.HouseTopLeft(house.Tile) + (new Vector2(_roof.Size.X - 4, 4) * _map.ArtScale), residents));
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
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        foreach (var plot in _freePlots)
        {
            DrawRect(plot, Palette.FreePlot, filled: false, width: 1);
        }

        foreach (var p in _placed)
        {
            p.Sprite.Draw(this, p.TopLeft, _map.ArtScale, p.Modulate);
        }

        var t = _map.TileSize;
        foreach (var (at, residents) in _badges)
        {
            DrawCircle(at, t * 0.16f, Palette.Warning);
            DrawString(ThemeDB.FallbackFont, at + new Vector2(-t * 0.1f, t * 0.08f), residents.ToString(), HorizontalAlignment.Left, -1, (int)(t * 0.28f), Colors.White);
        }
    }

    private void AddHouse(TilePos plot, Color roof, Color walls, bool lit)
    {
        var topLeft = _map.HouseTopLeft(plot);
        var wallsAt = topLeft + (new Vector2(0, _roof.Size.Y) * _map.ArtScale);
        var baseY = (plot.Y + 1) * _map.TileSize;
        _placed.Add(new Placed(baseY, _placed.Count, _roof, topLeft, roof));
        _placed.Add(new Placed(baseY, _placed.Count, _walls, wallsAt, walls));
        if (lit)
        {
            _placed.Add(new Placed(baseY, _placed.Count, _window, wallsAt, Colors.White));
        }
    }

    /// <summary>Burning for <see cref="BurningHours"/> after the fire, a ruin after that – until the plot is built on again.</summary>
    private void AddRuins(long tick, ref HashCode signature)
    {
        _rebuilt.Clear();
        foreach (var (plot, fireTick) in _ruins)
        {
            if (_usedPlots.Contains(plot))
            {
                _rebuilt.Add(plot);
                continue;
            }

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
        _placed.Add(new Placed(topLeft.Y + (sprite.Size.Y * _map.ArtScale), _placed.Count, sprite, topLeft, modulate));

    private void PlaceBottomCentred(SpriteSet sprite, Vector2 bottomCentre, Color modulate) =>
        Place(sprite, bottomCentre - (new Vector2(sprite.Size.X / 2, sprite.Size.Y) * _map.ArtScale), modulate);
}
