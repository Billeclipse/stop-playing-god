using Godot;
using Spg.Core;
using Spg.Core.Laws;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Draws the valley from Core state: grass, a river and forest around the town (receding as it grows), dirt
/// paths, crop fields coloured by the season, cottages (lit at night, reddening when crowded), the temple, the
/// plaza, the stockpile and building sites. Decor is generated from the world seed, so a world always looks the
/// same. Also describes whatever is under the mouse for tooltips. Presentation only – no rules.
/// </summary>
public sealed partial class TownView : Node2D
{
    /// <summary>How many tiles of countryside to draw around the playable map.</summary>
    public const int Border = 10;

    private readonly Dictionary<int, int> _occupancy = new();
    private readonly HashSet<TilePos> _usedPlots = new();
    private readonly List<Decor> _decor = new();
    private readonly List<Vector2> _river = new();
    private Simulation? _sim;
    private TileMapping _map = new(32);
    private float _townRadius;

    private readonly record struct Decor(Vector2 Position, DecorKind Kind, int Variant);

    private enum DecorKind
    {
        Tree,
        Rock,
        Tuft,
    }

    public void Bind(Simulation sim, TileMapping map, long seed)
    {
        _sim = sim;
        _map = map;
        GenerateDecor(seed);
        QueueRedraw();
    }

    /// <summary>Radius (in tiles) of the built-up area around the centre – the camera frames it, trees make room for it.</summary>
    public float TownRadiusTiles => _townRadius;

    public override void _Draw()
    {
        if (_sim is null)
        {
            return;
        }

        var layout = _sim.Layout;
        var t = _map.TileSize;
        var size = new Vector2(layout.Width, layout.Height) * t;
        var centre = _map.Centre(layout.Centre);
        _townRadius = TownRadius();

        DrawRect(new Rect2(-Border * t, -Border * t, size.X + (2 * Border * t), size.Y + (2 * Border * t)), Palette.Ground.Darkened(0.12f));
        DrawRect(new Rect2(Vector2.Zero, size), Palette.Ground);
        DrawRiver(t);

        var season = _sim.Clock.Season(_sim.State.Tick, _sim.Config.Work.HarvestSeasonAmplitude);
        var band = layout.FieldBandWidth * t;
        Art.Crops(this, new Rect2(t * 0.3f, t * 0.3f, band - (t * 0.6f), size.Y - (t * 0.6f)), t, season);
        Art.Crops(this, new Rect2(size.X - band + (t * 0.3f), t * 0.3f, band - (t * 0.6f), size.Y - (t * 0.6f)), t, season);

        DrawPaths(centre, t, band, size);
        DrawCircle(_map.Centre(layout.Plaza), t * 1.5f, new Color(0.6f, 0.56f, 0.48f));
        DrawArc(_map.Centre(layout.Plaza), t * 1.5f, 0, Mathf.Tau, 32, new Color(0.45f, 0.42f, 0.36f), 2);
        DrawCircle(_map.Centre(layout.Plaza), t * 0.25f, new Color(0.45f, 0.6f, 0.8f));

        DrawDecor(t, centre);
        DrawBuildings(t);
    }

    /// <summary>The id of the house at <paramref name="localPoint"/>, or null (a plain loop: called on mouse moves).</summary>
    public int? HouseAt(Vector2 localPoint)
    {
        if (_sim is null)
        {
            return null;
        }

        var t = _map.TileSize;
        var tile = new TilePos(Mathf.FloorToInt(localPoint.X / t), Mathf.FloorToInt(localPoint.Y / t));
        foreach (var house in _sim.State.Houses)
        {
            if (house.Tile == tile)
            {
                return house.Id;
            }
        }

        return null;
    }

    /// <summary>A short description of what is at <paramref name="localPoint"/>, for the hover tooltip (null = nothing).</summary>
    public string? Describe(Vector2 localPoint)
    {
        if (_sim is null)
        {
            return null;
        }

        var state = _sim.State;
        var layout = _sim.Layout;
        var t = _map.TileSize;
        var tile = new TilePos(Mathf.FloorToInt(localPoint.X / t), Mathf.FloorToInt(localPoint.Y / t));

        foreach (var house in state.Houses)
        {
            if (house.Tile == tile)
            {
                var residents = _occupancy.GetValueOrDefault(house.Id);
                var comfortable = _sim.Config.Needs.ComfortablePeoplePerHouse;
                var feel = residents > house.Capacity ? "over capacity – unhappy, crowding feeds chaos, builders are called"
                    : residents > comfortable ? "cramped – residents are a little unhappy"
                    : residents == 0 ? "empty" : "comfortable";
                return $"House #{house.Id}\n{residents} {(residents == 1 ? "resident" : "residents")} (room for {house.Capacity}) – {feel}";
            }
        }

        if (!state.Houses.Exists(h => h.Tile == tile) && state.Construction?.Tile != tile && layout.HousePlots.Contains(tile))
        {
            var free = layout.HousePlots.Count - state.Houses.Count - (state.Construction is null ? 0 : 1);
            return $"Free plot\nRoom for a house – {free} {(free == 1 ? "plot" : "plots")} left in the valley. When they are gone, people only crowd in.";
        }

        if (state.Construction is { } site && site.Tile == tile)
        {
            return $"New house being built\n{site.Progress / _sim.Config.Work.HouseCost:P0} done (builders add work every hour)";
        }

        if (tile == layout.Temple)
        {
            var worship = state.IsLawActive(WorshipLaw.Key) ? $"Worship law: everyone attends at {_sim.Config.Laws.WorshipHour:00}:00" : "Worship law not in force";
            return $"Temple\n{worship}. Faith feeds your Divine Power.";
        }

        if (tile == layout.Stockpile)
        {
            var perVillager = state.Population == 0 ? 0 : state.Food / state.Population;
            return $"Stockpile\n{state.Food:0} food ({perVillager:0.0} per villager). Villagers eat here; it rots a little every day.";
        }

        if (_map.Centre(layout.Plaza).DistanceTo(localPoint) < t * 1.5f)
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

    private void DrawRiver(float t)
    {
        for (var i = 1; i < _river.Count; i++)
        {
            DrawLine(_river[i - 1], _river[i], new Color(0.25f, 0.45f, 0.62f), t * 1.4f);
        }

        for (var i = 1; i < _river.Count; i++)
        {
            DrawLine(_river[i - 1], _river[i], new Color(0.38f, 0.6f, 0.78f), t * 0.9f);
        }
    }

    private void DrawPaths(Vector2 centre, float t, float band, Vector2 size)
    {
        DrawLine(new Vector2(band, centre.Y), new Vector2(size.X - band, centre.Y), Art.Path, t * 0.35f);
        DrawLine(new Vector2(centre.X, centre.Y - (t * 2)), new Vector2(centre.X, centre.Y + (t * 2)), Art.Path, t * 0.35f);
        foreach (var house in _sim!.State.Houses)
        {
            var door = _map.Centre(house.Tile) + new Vector2(0, t * 0.34f);
            DrawLine(door, new Vector2(door.X, centre.Y), Art.Path, t * 0.1f);
        }
    }

    private void DrawDecor(float t, Vector2 centre)
    {
        var clearing = (_townRadius + 2) * t;
        foreach (var d in _decor)
        {
            if (d.Kind != DecorKind.Tuft && d.Position.DistanceTo(centre) < clearing)
            {
                continue;
            }

            switch (d.Kind)
            {
                case DecorKind.Tree: Art.Tree(this, d.Position, t, d.Variant); break;
                case DecorKind.Rock: Art.Rock(this, d.Position, t, d.Variant); break;
                default:
                    var tuft = Palette.Ground.Darkened(0.18f);
                    DrawLine(d.Position, d.Position + new Vector2(-t * 0.06f, -t * 0.14f), tuft, 1.5f);
                    DrawLine(d.Position, d.Position + new Vector2(t * 0.02f, -t * 0.17f), tuft, 1.5f);
                    DrawLine(d.Position, d.Position + new Vector2(t * 0.08f, -t * 0.12f), tuft, 1.5f);
                    break;
            }
        }
    }

    /// <summary>
    /// Plots nobody has built on yet, drawn faintly, so the player can watch the valley fill up – once they are gone,
    /// new people only make the houses more crowded.
    /// </summary>
    private void DrawFreePlots(float t)
    {
        var state = _sim!.State;
        _usedPlots.Clear();
        foreach (var house in state.Houses)
        {
            _usedPlots.Add(house.Tile);
        }

        if (state.Construction is { } site)
        {
            _usedPlots.Add(site.Tile);
        }

        foreach (var plot in _sim.Layout.HousePlots)
        {
            if (!_usedPlots.Contains(plot))
            {
                var c = _map.Centre(plot);
                var half = t * 0.32f;
                DrawRect(new Rect2(c - new Vector2(half, half * 0.8f), new Vector2(half * 2, half * 1.6f)), Palette.FreePlot, filled: false, width: 1);
            }
        }
    }

    private void DrawBuildings(float t)
    {
        var state = _sim!.State;
        var layout = _sim.Layout;
        _occupancy.Clear();
        foreach (var v in state.Villagers)
        {
            if (v.HomeId is { } id)
            {
                _occupancy[id] = _occupancy.GetValueOrDefault(id) + 1;
            }
        }

        DrawFreePlots(t);
        var hour = _sim.Clock.HourOfDay(state.Tick);
        var evening = hour >= 19 || hour < 6;
        Art.Temple(this, _map.Centre(layout.Temple), t);
        Art.Stockpile(this, _map.Centre(layout.Stockpile), t, StockpileFill());

        foreach (var house in state.Houses)
        {
            var residents = _occupancy.GetValueOrDefault(house.Id);
            var crowding = Mathf.Clamp((residents - house.Capacity) / (float)house.Capacity, 0, 1);
            Art.House(this, _map.Centre(house.Tile), t, Art.RoofFor(house.Id), evening && residents > 0, crowding);
            if (residents > house.Capacity)
            {
                var badge = _map.Centre(house.Tile) + new Vector2(t * 0.36f, -t * 0.42f);
                DrawCircle(badge, t * 0.16f, Palette.Warning);
                DrawString(ThemeDB.FallbackFont, badge + new Vector2(-t * 0.1f, t * 0.08f), residents.ToString(), HorizontalAlignment.Left, -1, (int)(t * 0.28f), Colors.White);
            }
        }

        if (state.Construction is { } site)
        {
            Art.ConstructionSite(this, _map.Centre(site.Tile), t, (float)(site.Progress / _sim.Config.Work.HouseCost));
        }
    }

    private float StockpileFill()
    {
        var state = _sim!.State;
        var perVillager = state.Population == 0 ? 0 : state.Food / state.Population;
        return Mathf.Clamp((float)(perVillager / (2 * _sim.Config.Decision.FoodTargetPerCapita)), 0, 1);
    }

    private float TownRadius()
    {
        var layout = _sim!.Layout;
        var centre = layout.Centre;
        float radius = _sim.Config.Layout.CentreRadius + 1;
        foreach (var house in _sim.State.Houses)
        {
            radius = Mathf.Max(radius, Mathf.Max(Mathf.Abs(house.Tile.X - centre.X), Mathf.Abs(house.Tile.Y - centre.Y)) + 1);
        }

        if (_sim.State.Construction is { } site)
        {
            radius = Mathf.Max(radius, Mathf.Max(Mathf.Abs(site.Tile.X - centre.X), Mathf.Abs(site.Tile.Y - centre.Y)) + 1);
        }

        return radius;
    }

    /// <summary>Trees and rocks across the valley (not on fields), and a river along the far side – all from the seed.</summary>
    private void GenerateDecor(long seed)
    {
        _decor.Clear();
        _river.Clear();
        var layout = _sim!.Layout;
        var t = _map.TileSize;
        var rng = new Spg.Core.Randomness.SeededRandom(seed ^ 0x7EE5);
        for (var y = -Border; y < layout.Height + Border; y++)
        {
            for (var x = -Border; x < layout.Width + Border; x++)
            {
                var inside = x >= 0 && y >= 0 && x < layout.Width && y < layout.Height;
                if (inside && layout.IsField(new TilePos(x, y)))
                {
                    continue;
                }

                var pos = new Vector2((x + (float)rng.NextDouble()) * t, (y + 0.6f + (float)(rng.NextDouble() * 0.4)) * t);
                var roll = rng.NextDouble();
                var density = inside ? 0.18 : 0.5;
                if (roll < density)
                {
                    _decor.Add(new Decor(pos, rng.NextDouble() < 0.85 ? DecorKind.Tree : DecorKind.Rock, rng.NextInt(12)));
                }
                else if (roll < density + 0.25)
                {
                    _decor.Add(new Decor(pos, DecorKind.Tuft, 0));
                }
            }
        }

        _decor.Sort((a, b) => a.Position.Y.CompareTo(b.Position.Y));

        // A river curving down the countryside just beyond the right-hand fields.
        var riverX = (layout.Width + 2.5f) * t;
        for (var y = -Border; y <= layout.Height + Border; y++)
        {
            var wobble = Mathf.Sin(y * 0.45f + (float)(seed % 7)) * t * 0.9f;
            _river.Add(new Vector2(riverX + wobble, y * t));
        }

        _decor.RemoveAll(d => Mathf.Abs(d.Position.X - riverX) < t * 1.6f);
    }
}
