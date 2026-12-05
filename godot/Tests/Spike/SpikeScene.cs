using Godot;
using Spg.Core;
using Spg.Core.Model;

namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// Everything that stands up, y-sorted together (people walk behind houses and trees): lone trees and rocks, houses
/// by state, the temple, the stockpile and the villagers – then the badges and emotes on top. Reads Core state only.
/// The crowd cap draws at most <see cref="CrowdCap"/> people per tile with a "+N" badge (design-v0.3 §A6).
/// </summary>
public sealed partial class SpikeScene : Node2D
{
    private const int T = SpikePack.Tile;
    private const float ChildScale = 0.75f;
    private const int EmoteBudget = 20;

    private static readonly Color[] Roofs =
    [
        new(1f, 0.55f, 0.45f), new(0.95f, 0.72f, 0.5f), new(0.8f, 0.85f, 1f), new(0.78f, 0.95f, 0.72f), new(1f, 0.86f, 0.55f),
    ];

    private static readonly Color[] Clothes =
    [
        new(1f, 0.7f, 0.7f), new(0.7f, 0.85f, 1f), new(0.75f, 1f, 0.75f), new(1f, 0.95f, 0.65f), new(0.9f, 0.75f, 1f), Colors.White,
    ];

    private readonly List<(float BaseY, Action Draw)> _props = new();
    private readonly List<Action> _overlay = new();

    public SpikePack Pack { get; set; } = null!;

    public SpikeTerrain Terrain { get; set; } = null!;

    public Simulation Sim { get; set; } = null!;

    /// <summary>Plots whose house burned and where nothing stands now, with the tick of the fire.</summary>
    public IReadOnlyList<(TilePos Tile, long Tick)> Fires { get; set; } = [];

    /// <summary>At most this many people drawn per tile (0 = no cap).</summary>
    public int CrowdCap { get; set; }

    public bool Emotes { get; set; } = true;

    public Font Font { get; set; } = ThemeDB.FallbackFont;

    /// <summary>How many villagers were drawn and how many the cap hid (for the caption).</summary>
    public (int Drawn, int Hidden) Counts { get; private set; }

    public override void _Draw()
    {
        _props.Clear();
        _overlay.Clear();
        AddDecor();
        AddBuildings();
        AddPeople();
        _props.Sort((a, b) => a.BaseY.CompareTo(b.BaseY));
        foreach (var p in _props)
        {
            p.Draw();
        }

        foreach (var o in _overlay)
        {
            o();
        }
    }

    private void AddDecor()
    {
        var b = SpikeTerrain.Border;
        for (var y = -b; y < Terrain.Height + b; y++)
        {
            for (var x = -b; x < Terrain.Width + b; x++)
            {
                var hash = Terrain.Hash(x, y);
                var kind = Terrain.Decor(x, y);
                var forestTree = Terrain.IsForest(x, y) && Pack.Forest(true, true, true, true) is null && x % 2 == 0 && y % 2 == 0;
                if (kind < 0 && !forestTree)
                {
                    continue;
                }

                var sprite = kind == 1 ? Pack.Rock(hash) : Pack.Tree(hash / 7);
                var feet = new Vector2((x + (forestTree ? 1f : 0.5f)) * T, (y + (forestTree ? 2 : 1)) * T);
                AddSprite(sprite, feet, Colors.White);
            }
        }
    }

    private void AddBuildings()
    {
        var state = Sim.State;
        var occupancy = new Dictionary<int, int>();
        foreach (var v in state.Villagers)
        {
            if (v.HomeId is { } id)
            {
                occupancy[id] = occupancy.GetValueOrDefault(id) + 1;
            }
        }

        foreach (var house in state.Houses)
        {
            var residents = occupancy.GetValueOrDefault(house.Id);
            var topLeft = Centred(house.Tile, Pack.House.Size);
            AddComposite(Pack.House, topLeft, Roofs[(int)((uint)house.Id * 2654435761u % (uint)Roofs.Length)], Colors.White);
            if (residents > house.Capacity)
            {
                var badge = topLeft + new Vector2(Pack.House.Size.X - 3, 1);
                _overlay.Add(() => Badge(badge, residents.ToString(), new Color(0.85f, 0.15f, 0.12f)));
            }
        }

        if (state.Construction is { } site)
        {
            var stage = Math.Clamp((int)(site.Progress / Sim.Config.Work.HouseCost * 3), 0, 2);
            var c = Pack.Construction(stage);
            AddComposite(c, Centred(site.Tile, c.Size), Colors.White, Colors.White);
        }

        foreach (var (tile, tick) in Fires)
        {
            if (state.Houses.Exists(h => h.Tile == tile) || state.Construction?.Tile == tile)
            {
                continue;
            }

            var burning = state.Tick - tick < 24;
            var c = burning ? Pack.House : Pack.Ruin;
            var topLeft = Centred(tile, c.Size);
            AddComposite(c, topLeft, burning ? new Color(1f, 0.6f, 0.4f) : Colors.White, burning ? Colors.White : Pack.RuinTint);
            if (burning)
            {
                _overlay.Add(() => Flames(topLeft, c.Size));
            }
        }

        var temple = Sim.Layout.Temple;
        AddComposite(Pack.Temple, new Vector2(((temple.X + 0.5f) * T) - (Pack.Temple.Size.X / 2), ((temple.Y + 1) * T) - Pack.Temple.Size.Y), Colors.White, Colors.White);
        AddStockpile();
    }

    private void AddStockpile()
    {
        var state = Sim.State;
        var perHead = state.Population == 0 ? 0 : state.Food / state.Population;
        var fill = Math.Clamp(perHead / (2 * Sim.Config.Decision.FoodTargetPerCapita), 0, 1);
        var pieces = (int)Math.Round(fill * 6);
        var c = Sim.Layout.Stockpile;
        for (var i = 0; i < pieces; i++)
        {
            var feet = new Vector2((c.X + 0.5f + ((i % 3) - 1)) * T, ((c.Y + 1) * T) - ((i / 3) * 6));
            AddSprite(Pack.StockpilePiece(i), feet, Colors.White);
        }
    }

    private void AddPeople()
    {
        var map = new TileMapping(T);
        var perTile = new Dictionary<TilePos, int>();
        int drawn = 0, hidden = 0, emotes = 0;
        foreach (var v in Sim.State.Villagers.OrderBy(v => v.Id))
        {
            if (v.Activity is Activity.Sleep or Activity.Reproduce)
            {
                continue; // indoors, as VillagersLayer does
            }

            var count = perTile[v.Tile] = perTile.GetValueOrDefault(v.Tile) + 1;
            if (CrowdCap > 0 && count > CrowdCap)
            {
                hidden++;
                continue;
            }

            drawn++;
            var feet = map.Centre(v.Tile) + map.Jitter(v.Id) + new Vector2(0, T * 0.3f);
            var sprite = Pack.Person(v.Stage, v.Sex, v.Id);
            var scale = v.Stage == LifeStage.Child ? ChildScale : 1f;
            var tint = Pack.TintPeople ? Clothes[(int)(((uint)v.Id * 40503u) % (uint)Clothes.Length)] : Colors.White;
            AddSprite(sprite, feet, tint, scale);
            if (Emotes && emotes < EmoteBudget && EmoteFor(v) is { } kind && Pack.Emote(kind) is { } balloon)
            {
                emotes++;
                var head = feet - new Vector2(0, (sprite.Size.Y * scale) + 1);
                var icon = Pack.EmoteIcon(kind);
                _overlay.Add(() => Emote(balloon, icon, head));
            }
        }

        if (CrowdCap > 0)
        {
            foreach (var (tile, count) in perTile)
            {
                if (count > CrowdCap)
                {
                    var at = new Vector2((tile.X + 0.5f) * T, tile.Y * T);
                    _overlay.Add(() => Badge(at, $"+{count - CrowdCap}", new Color(0.15f, 0.15f, 0.2f, 0.85f)));
                }
            }
        }

        Counts = (drawn, hidden);
    }

    /// <summary>Some villagers (about 1 in 9) show what they feel, read from their needs and activity.</summary>
    private static SpikeEmote? EmoteFor(Villager v)
    {
        var roll = (uint)v.Id * 2654435761u >> 7;
        if (roll % 9 != 0)
        {
            return null;
        }

        if (v.Needs.Hunger > 60)
        {
            return SpikeEmote.Food;
        }

        if (v.Needs.Happiness < 40)
        {
            return SpikeEmote.Anger;
        }

        return v.Activity switch
        {
            Activity.Socialise => roll % 2 == 0 ? SpikeEmote.Heart : SpikeEmote.Music,
            Activity.Worship => SpikeEmote.Music,
            Activity.StealFood => SpikeEmote.Alert,
            Activity.Idle => SpikeEmote.Question,
            _ => v.Needs.Energy < 30 ? SpikeEmote.Sleep : v.Needs.Happiness < 55 ? SpikeEmote.Sad : null,
        };
    }

    private static Vector2 Centred(TilePos tile, Vector2 size) => new Vector2((tile.X + 0.5f) * T, (tile.Y + 0.5f) * T) - (size / 2);

    private void AddSprite(SpikeSprite sprite, Vector2 feet, Color tint, float scale = 1)
    {
        var size = sprite.Size * scale;
        var rect = new Rect2(new Vector2(feet.X - (size.X / 2), feet.Y - size.Y), size);
        _props.Add((feet.Y, () => DrawTextureRectRegion(sprite.Texture, rect, sprite.Region, tint)));
    }

    private void AddComposite(SpikeComposite c, Vector2 topLeft, Color roofTint, Color tint)
    {
        _props.Add((topLeft.Y + c.Size.Y, () =>
        {
            foreach (var piece in c.Pieces)
            {
                var colour = piece.Roof ? roofTint * tint : tint;
                DrawTextureRectRegion(piece.Sprite.Texture, new Rect2(topLeft + piece.Offset, piece.Sprite.Size), piece.Sprite.Region, colour);
            }
        }));
    }

    private void Emote(SpikeSprite balloon, SpikeSprite? icon, Vector2 head)
    {
        var at = head - new Vector2(balloon.Size.X / 2, balloon.Size.Y);
        DrawTextureRectRegion(balloon.Texture, new Rect2(at, balloon.Size), balloon.Region);
        if (icon is { } i)
        {
            DrawTextureRectRegion(i.Texture, new Rect2(at + new Vector2(3, 2), new Vector2(10, 10)), i.Region);
        }
    }

    private void Badge(Vector2 centre, string text, Color background)
    {
        const int size = 8;
        var width = Font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X + 3;
        var rect = new Rect2(centre.X - (width / 2), centre.Y - 5, width, 9);
        DrawRect(rect, background);
        DrawString(Font, new Vector2(rect.Position.X + 2, rect.Position.Y + 7), text, HorizontalAlignment.Left, -1, size, Colors.White);
    }

    /// <summary>No fire sprite in the Tiny family: a few pixel flames (the procedural fallback G3 would replace with particles).</summary>
    private void Flames(Vector2 topLeft, Vector2 size)
    {
        for (var i = 0; i < 4; i++)
        {
            var x = topLeft.X + 4 + (i * (size.X - 8) / 3);
            var h = 6 + ((i * 5) % 4);
            DrawRect(new Rect2(x - 2, topLeft.Y - h + 4, 4, h), new Color(0.95f, 0.35f, 0.1f));
            DrawRect(new Rect2(x - 1, topLeft.Y - h + 7, 2, h - 3), new Color(1f, 0.85f, 0.3f));
        }
    }
}
