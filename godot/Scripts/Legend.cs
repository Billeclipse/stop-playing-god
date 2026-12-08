using Godot;

namespace StopPlayingGod;

/// <summary>
/// A small key to the pictures on the map (people by age, houses, crowded houses, temple, stockpile, plaza,
/// building site, fields, law breakers). World items come from the same <see cref="SpriteCatalog"/> as the map,
/// people included (D92); the law-breaker mark is still <see cref="Art"/>'s until the emotes (G3). Sized to its content; the header
/// ("Legend ▾ / ▸") or the L key collapses and expands it.
/// </summary>
public sealed partial class Legend : Control
{
    private const float Row = 22;
    private const float Pad = 8;
    private const float IconColumn = 40;
    private const float HeaderHeight = 24;
    private const int FontSize = 12;
    private const float Margin = 10;

    private static readonly string[] Labels =
    [
        "Child · adult · elder", "House (lit = someone home)", "House count (white ok, amber/red over)", "Temple",
        "Stockpile (crates = food)", "Plaza", "Building site", "Free plot (room for a house)", "Fields (crops follow the season)", "Broke a law", "+N more here (click again: next)",
    ];

    /// <summary>Largest icon, in pixels: catalog sprites are scaled down to fit this square.</summary>
    private const float IconBox = 20;

    private readonly SpriteCatalog _catalog;
    private readonly float _expandedWidth;
    private readonly float _collapsedWidth;
    private readonly string _header;
    private bool _expanded;

    public Legend(bool expanded, SpriteCatalog catalog)
    {
        _catalog = catalog;
        _expanded = expanded;
        _header = $"Legend ({KeyBindings.Name(KeyBindings.Legend)})";
        MouseFilter = MouseFilterEnum.Stop;
        var font = ThemeDB.FallbackFont;
        var widest = 0f;
        foreach (var label in Labels)
        {
            widest = Mathf.Max(widest, font.GetStringSize(label, HorizontalAlignment.Left, -1, FontSize).X);
        }

        _collapsedWidth = Pad + font.GetStringSize(_header, HorizontalAlignment.Left, -1, FontSize).X + 24;
        _expandedWidth = Mathf.Ceil(Mathf.Max(_collapsedWidth, Pad + IconColumn + widest + Pad));
        AnchorLeft = 0;
        AnchorRight = 0;
        AnchorTop = 1;
        AnchorBottom = 1;
        Relayout();
    }

    public bool Expanded
    {
        get => _expanded;
        set
        {
            if (_expanded != value)
            {
                _expanded = value;
                Relayout();
            }
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click && click.Position.Y <= HeaderHeight)
        {
            Expanded = !Expanded;
            AcceptEvent();
        }
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Palette.Panel with { A = 0.85f });
        var font = ThemeDB.FallbackFont;
        var arrow = new Vector2(Size.X - 14, HeaderHeight / 2);
        if (_expanded)
        {
            Art.Triangle(this, arrow + new Vector2(-5, -3), arrow + new Vector2(5, -3), arrow + new Vector2(0, 3), Palette.TextDim);
        }
        else
        {
            Art.Triangle(this, arrow + new Vector2(-3, -5), arrow + new Vector2(-3, 5), arrow + new Vector2(3, 0), Palette.TextDim);
        }

        DrawString(font, new Vector2(Pad, 17), _header, HorizontalAlignment.Left, -1, FontSize, Colors.White);
        if (!_expanded)
        {
            return;
        }

        for (var i = 0; i < Labels.Length; i++)
        {
            var y = HeaderHeight + (i * Row);
            DrawIcon(i, new Vector2(Pad + 14, y + 14));
            DrawString(font, new Vector2(Pad + IconColumn, y + 15), Labels[i], HorizontalAlignment.Left, -1, FontSize, Palette.TextDim);
        }
    }

    private void Relayout()
    {
        var height = HeaderHeight + (_expanded ? (Labels.Length * Row) + Pad : 0);
        var width = _expanded ? _expandedWidth : _collapsedWidth;
        CustomMinimumSize = new Vector2(width, height);
        OffsetLeft = Margin;
        OffsetRight = Margin + width;
        OffsetBottom = -Margin - DemandRail.Height;
        OffsetTop = -Margin - DemandRail.Height - height;
        QueueRedraw();
    }

    private void DrawIcon(int i, Vector2 at)
    {
        switch (i)
        {
            case 0:
                Person(SpriteKeys.Woman + ".0", at + new Vector2(-11, 8), _catalog.People.ChildScale);
                Person(SpriteKeys.Man + ".0", at + new Vector2(0, 8), 1);
                Person(SpriteKeys.ElderWoman + ".0", at + new Vector2(11, 8), 1);
                break;
            case 1: House(at, Colors.White, lit: true); break;
            case 2:
                House(at, _catalog.Tint(SpriteKeys.CrowdedTint), lit: false);
                MiniBadge(at + new Vector2(7, -9), "7", MapBadges.HouseColour(7, 5));
                break;
            case 3: Sprite(SpriteKeys.Temple, at, Colors.White, IconBox * 1.6f); break;
            case 4: Sprite(SpriteKeys.Stockpile + ".4", at, Colors.White, IconBox * 1.6f); break;
            case 5:
                Sprite(SpriteKeys.Plaza[4], at, Colors.White, 16);
                Sprite(SpriteKeys.Well, at, Colors.White, 16);
                break;
            case 6: Sprite(SpriteKeys.HouseSite[1], at, Colors.White, IconBox); break;
            case 7: DrawRect(new Rect2(at + new Vector2(-8, -10), new Vector2(16, 16)), Palette.FreePlot with { A = 0.5f }, filled: false, width: 1); break;
            case 8:
                Sprite(SpriteKeys.SoilMid + ".0", at, Colors.White, 16);
                Sprite(SpriteKeys.CropBySeason[1] + ".0", at, Colors.White, 16);
                break;
            case 9: Art.LawBrokenIcon(this, at + new Vector2(0, 16), 22, 1); break;
            case 10: MiniBadge(at, "+N", Colors.White); break;
        }
    }

    /// <summary>A villager body from the catalog, feet at <paramref name="feet"/>, in its sheet colours.</summary>
    private void Person(string key, Vector2 feet, float scale)
    {
        var sprite = _catalog.Get(key);
        var s = scale * 18 / sprite.Size.Y;
        sprite.Draw(this, feet - new Vector2(sprite.Size.X * s / 2, sprite.Size.Y * s), s, Colors.White);
    }

    /// <summary>The map's badge style in small: dark pill, coloured number.</summary>
    private void MiniBadge(Vector2 centre, string text, Color colour)
    {
        var font = ThemeDB.FallbackFont;
        var size = font.GetStringSize(text, HorizontalAlignment.Left, -1, 10);
        var rect = new Rect2((centre - (size / 2) - new Vector2(2, 0)).Round(), (size + new Vector2(4, 0)).Round());
        DrawRect(rect.Grow(1), new Color(0, 0, 0, 0.9f));
        DrawRect(rect, new Color(0.08f, 0.08f, 0.1f));
        DrawString(font, new Vector2(rect.Position.X + 2, rect.Position.Y + font.GetAscent(10)), text, HorizontalAlignment.Left, -1, 10, colour);
    }

    /// <summary>A house as on the map: tinted roof, walls (reddened when <paramref name="walls"/> says so), lit windows.</summary>
    private void House(Vector2 at, Color walls, bool lit)
    {
        var roof = _catalog.Get(SpriteKeys.HouseRoof);
        var size = new Vector2(roof.Size.X, roof.Size.Y * 2);
        var scale = IconBox / Mathf.Max(size.X, size.Y);
        var topLeft = IconTopLeft(at, size * scale);
        roof.Draw(this, topLeft, scale, _catalog.Tint(SpriteKeys.RoofTint, 1));
        var wallsAt = topLeft + new Vector2(0, roof.Size.Y * scale);
        _catalog.Get(SpriteKeys.HouseWalls).Draw(this, wallsAt, scale, walls);
        if (lit)
        {
            _catalog.Get(SpriteKeys.HouseWindowLit).Draw(this, wallsAt, scale, Colors.White);
        }
    }

    /// <summary>A catalog sprite centred on the icon spot, scaled down (never up) to fit <paramref name="box"/> pixels.</summary>
    private void Sprite(string key, Vector2 at, Color modulate, float box)
    {
        var sprite = _catalog.Get(key);
        var scale = Mathf.Min(1, box / Mathf.Max(sprite.Size.X, sprite.Size.Y));
        sprite.Draw(this, IconTopLeft(at, sprite.Size * scale), scale, modulate);
    }

    /// <summary>Icons sit on the row's baseline, centred on the icon column; whole pixels so 1:1 sprites stay crisp.</summary>
    private static Vector2 IconTopLeft(Vector2 at, Vector2 size) => new(Mathf.Round(at.X - (size.X / 2)), Mathf.Round(at.Y + 6 - size.Y));
}
