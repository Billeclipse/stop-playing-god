using Godot;
using Spg.Core;
using Spg.Core.Model;

namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// One off-screen frame at the shot's window size, laid out like the game: the map viewport where Main puts it
/// (below the 44 px top bar, left of the 300 px side panel, above the 140 px demand rail, all × the UI scale) and
/// placeholder HUD areas carrying a caption, the pack sheet and the Pixel UI / pixel-font sample. The map viewport
/// alone turns on 2D pixel snapping; filtering is nearest via the world node's <c>TextureFilter</c> – no project
/// setting changes.
/// </summary>
public sealed partial class SpikeFrame : SubViewport
{
    private static readonly Rect2 MapLogical = new(0, Hud.TopBarHeight, 1280 - Hud.SidePanelWidth, 720 - Hud.TopBarHeight - DemandRail.Height);

    public string Caption { get; private set; } = string.Empty;

    public SpikeScene? Scene { get; private set; }

    /// <summary>Builds the frame; call before adding it to the tree.</summary>
    public void Setup(SpikeShot shot, SpikePack? pack, Simulation sim, long seed, IReadOnlyList<(TilePos Tile, long Tick)> fires, Font pixelFont)
    {
        var s = shot.UiScale;
        Size = new Vector2I(shot.Width, shot.Height);
        RenderTargetUpdateMode = UpdateMode.Always;
        var mapRect = new Rect2(MapLogical.Position * s, MapLogical.Size * s);

        AddChild(new ColorRect { Color = new Color(0.08f, 0.09f, 0.11f), Size = new Vector2(shot.Width, shot.Height) });
        var map = BuildMap(shot, pack, sim, seed, fires, pixelFont, mapRect.Size, out var zoom);
        AddChild(map);
        AddChild(new TextureRect
        {
            Texture = map.GetTexture(),
            Position = mapRect.Position,
            Size = mapRect.Size,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        });

        Caption = CaptionFor(shot, pack, sim, zoom);
        var hud = new Node2D { Scale = new Vector2(s, s) };
        AddChild(hud);
        hud.AddChild(new ColorRect { Color = new Color(0.13f, 0.14f, 0.17f), Size = new Vector2(1280, Hud.TopBarHeight) });
        hud.AddChild(new Label { Text = Caption, Position = new Vector2(8, 4), Size = new Vector2(1264, 36), AutowrapMode = TextServer.AutowrapMode.WordSmart });
        hud.AddChild(new ColorRect { Color = new Color(0.11f, 0.12f, 0.15f), Position = new Vector2(MapLogical.End.X, Hud.TopBarHeight), Size = new Vector2(Hud.SidePanelWidth, 720) });
        hud.AddChild(new ColorRect { Color = new Color(0.1f, 0.1f, 0.13f), Position = new Vector2(0, MapLogical.End.Y), Size = new Vector2(MapLogical.Size.X, DemandRail.Height) });
        if (pack is not null)
        {
            hud.AddChild(new SpikeLegend { Pack = pack, Position = new Vector2(MapLogical.End.X + 8, Hud.TopBarHeight + 8) });
            AddUiSample(hud, sim, pixelFont);
        }
        else
        {
            hud.AddChild(new Label { Text = "Today's procedural art (Art.cs, TownView, VillagersLayer), unchanged.", Position = new Vector2(12, MapLogical.End.Y + 12) });
        }
    }

    private SubViewport BuildMap(SpikeShot shot, SpikePack? pack, Simulation sim, long seed, IReadOnlyList<(TilePos Tile, long Tick)> fires, Font pixelFont, Vector2 size, out float zoom)
    {
        var map = new SubViewport
        {
            Size = new Vector2I((int)size.X, (int)size.Y),
            RenderTargetUpdateMode = UpdateMode.Always,
            Snap2DTransformsToPixel = pack is not null,
            Snap2DVerticesToPixel = pack is not null,
        };
        var world = new Node2D { TextureFilter = pack is null ? CanvasItem.TextureFilterEnum.Linear : CanvasItem.TextureFilterEnum.Nearest };
        map.AddChild(world);
        float tile;
        if (pack is null)
        {
            tile = Main.TileSize;
            var mapping = new TileMapping(tile);
            var town = new TownView();
            var people = new VillagersLayer();
            world.AddChild(town);
            world.AddChild(people);
            town.Bind(sim, mapping, seed);
            people.Reset(mapping);
            people.Sync(sim);
        }
        else
        {
            tile = SpikePack.Tile;
            var site = sim.State.Construction is { } c ? new[] { c.Tile } : Array.Empty<TilePos>();
            var terrain = new SpikeTerrain(sim.Layout, seed, sim.State.Houses.Select(h => h.Tile).Concat(site));
            world.AddChild(new SpikeGround { Pack = pack, Terrain = terrain, Sim = sim });
            Scene = new SpikeScene { Pack = pack, Terrain = terrain, Sim = sim, Fires = fires, CrowdCap = shot.CrowdCap, Font = pixelFont };
            world.AddChild(Scene);
        }

        var valley = new Vector2(sim.Layout.Width, sim.Layout.Height) * tile;
        var fit = Mathf.Min(size.X / valley.X, size.Y / valley.Y);
        zoom = shot.IntegerZoom > 0 ? shot.IntegerZoom : fit;
        var centre = shot.IntegerZoom > 0
            ? new Vector2(sim.Layout.Centre.X + 0.5f, sim.Layout.Centre.Y + 0.5f) * tile
            : valley / 2;
        var camera = new Camera2D { Zoom = new Vector2(zoom, zoom), Position = centre };
        map.AddChild(camera);
        return map;
    }

    private static string CaptionFor(SpikeShot shot, SpikePack? pack, Simulation sim, float zoom)
    {
        string[] seasons = ["spring", "summer", "autumn", "winter"];
        var tick = sim.State.Tick;
        var name = pack?.Name ?? "Today's procedural art";
        var visible = MapLogical.Size * shot.UiScale / zoom / SpikePack.Tile;
        var cropped = visible.X < sim.Layout.Width || visible.Y < sim.Layout.Height;
        var zoomText = shot.IntegerZoom > 0
            ? $"integer zoom {shot.IntegerZoom}x ({(cropped ? $"cropped: {visible.X:0}x{visible.Y:0} of 28x22 tiles" : "whole valley fits")})"
            : $"fit zoom x{zoom:0.00} (whole valley)";
        if (pack is null)
        {
            zoomText = $"fit zoom x{zoom:0.00} on 32 px tiles (whole valley)";
        }

        var cap = pack is null ? string.Empty : shot.CrowdCap > 0 ? $" · crowd cap {shot.CrowdCap}/tile" : " · crowd cap off";
        return $"ART SPIKE (G0) · {name} · {sim.State.Population} people, {sim.State.Houses.Count} houses, seed 42, year {sim.Clock.YearAt(tick)} {seasons[sim.Clock.SeasonIndex(tick)]} {sim.Clock.HourOfDay(tick):00}:00 · {zoomText}{cap} · {shot.Width}x{shot.Height} (map {MapLogical.Size.X * shot.UiScale:0}x{MapLogical.Size.Y * shot.UiScale:0})";
    }

    /// <summary>For G4: a Pixel UI 9-slice panel with Kenney's pixel font, next to today's HUD look and font.</summary>
    private static void AddUiSample(Node2D hud, Simulation sim, Font pixelFont)
    {
        var top = MapLogical.End.Y + 10;
        var text = $"Year {sim.Clock.YearAt(sim.State.Tick)}   Pop {sim.State.Population}   Food {sim.State.Food:0}\nMara prays for rain.  [Bless] [Refuse]";
        var panel = new NinePatchRect
        {
            Texture = GD.Load<Texture2D>("res://assets/pixel-ui-pack/tan.png"),
            PatchMarginLeft = 16, PatchMarginTop = 16, PatchMarginRight = 16, PatchMarginBottom = 16,
            Position = new Vector2(10, top), Size = new Vector2(470, 120),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        hud.AddChild(panel);
        var pixel = new Label { Text = "Pixel UI panel + kenpixel 16 px\n" + text, Position = new Vector2(16, 14), Size = new Vector2(440, 96) };
        pixel.AddThemeFontOverride("font", pixelFont);
        pixel.AddThemeFontSizeOverride("font_size", 16);
        pixel.AddThemeColorOverride("font_color", new Color(0.25f, 0.16f, 0.1f));
        panel.AddChild(pixel);

        var today = new Panel { Position = new Vector2(500, top), Size = new Vector2(470, 120) };
        hud.AddChild(today);
        today.AddChild(new Label { Text = "Today: default theme + default font\n" + text, Position = new Vector2(16, 14), Size = new Vector2(440, 96) });
    }
}
