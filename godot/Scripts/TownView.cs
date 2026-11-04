using Godot;
using Spg.Core;

namespace StopPlayingGod;

/// <summary>Draws the ground, fields, plaza, temple, stockpile, houses and the construction site from Core state.</summary>
public sealed partial class TownView : Node2D
{
    private Simulation? _sim;
    private readonly Dictionary<int, int> _occupancy = new();
    private TileMapping _map = new(20);

    public void Bind(Simulation sim, TileMapping map)
    {
        _sim = sim;
        _map = map;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_sim is null)
        {
            return;
        }

        var layout = _sim.Layout;
        var size = new Vector2(layout.Width, layout.Height) * _map.TileSize;
        DrawRect(new Rect2(Vector2.Zero, size), Palette.Ground);

        var band = layout.FieldBandWidth * _map.TileSize;
        DrawRect(new Rect2(0, 0, band, size.Y), Palette.Field);
        DrawRect(new Rect2(size.X - band, 0, band, size.Y), Palette.Field);

        for (var x = 0; x <= layout.Width; x++)
        {
            DrawLine(new Vector2(x * _map.TileSize, 0), new Vector2(x * _map.TileSize, size.Y), Palette.GridLine);
        }

        for (var y = 0; y <= layout.Height; y++)
        {
            DrawLine(new Vector2(0, y * _map.TileSize), new Vector2(size.X, y * _map.TileSize), Palette.GridLine);
        }

        var plaza = _map.Centre(layout.Plaza);
        DrawCircle(plaza, _map.TileSize * 1.6f, Palette.Plaza);
        DrawRect(_map.Rect(layout.Temple, 2), Palette.Temple);
        DrawStockpile(layout.Stockpile);
        DrawHouses();
        DrawConstruction();
    }

    private void DrawStockpile(Spg.Core.Model.TilePos tile)
    {
        var state = _sim!.State;
        var rect = _map.Rect(tile, 1);
        DrawRect(rect, Palette.HouseOutline);
        // Bar height: food per villager; full at twice the store the villagers aim for (decision.foodTargetPerCapita).
        var perCapita = state.Population == 0 ? 0 : state.Food / state.Population;
        var fill = Mathf.Clamp((float)(perCapita / (2 * _sim.Config.Decision.FoodTargetPerCapita)), 0, 1);
        var bar = new Rect2(rect.Position.X + 2, rect.End.Y - 2 - ((rect.Size.Y - 4) * fill), rect.Size.X - 4, (rect.Size.Y - 4) * fill);
        DrawRect(bar, Palette.Stockpile);
    }

    private void DrawHouses()
    {
        var occupancy = _occupancy;
        occupancy.Clear();
        foreach (var v in _sim!.State.Villagers)
        {
            if (v.HomeId is { } id)
            {
                occupancy[id] = occupancy.GetValueOrDefault(id) + 1;
            }
        }

        foreach (var house in _sim.State.Houses)
        {
            var rect = _map.Rect(house.Tile, 2);
            var crowd = Mathf.Clamp((occupancy.GetValueOrDefault(house.Id) - house.Capacity) / (float)house.Capacity, 0, 1);
            DrawRect(rect, Palette.House.Lerp(Palette.HouseCrowded, crowd));
            DrawRect(rect, Palette.HouseOutline, filled: false, width: 1.5f);
        }
    }

    private void DrawConstruction()
    {
        if (_sim!.State.Construction is not { } site)
        {
            return;
        }

        var rect = _map.Rect(site.Tile, 2);
        DrawRect(rect, Palette.Construction, filled: false, width: 1.5f);
        var progress = Mathf.Clamp((float)(site.Progress / _sim.Config.Work.HouseCost), 0, 1);
        DrawRect(new Rect2(rect.Position, new Vector2(rect.Size.X * progress, 3)), Palette.Construction);
    }
}
