using Godot;

namespace StopPlayingGod;

/// <summary>
/// A small key to the pictures on the map (people by age, houses, crowded houses, temple, stockpile, plaza,
/// building site, fields, law breakers, tie lines). World items come from the same <see cref="SpriteCatalog"/> as the map,
/// people included (D92), and the law-breaker's "!" balloon (D93). Sized to its content; the header
/// ("LEGEND (L)" with a Pixel UI arrow) or the L key collapses and expands it. Drawn on the theme's panel box, labels
/// in prose at 14 px, header and badge numbers in KenPixel (D94); the boxes and fonts are the theme's, looked up once.
/// </summary>
public sealed partial class Legend : Control
{
    private const float Row = 22;
    private const float Pad = 10;
    private const float IconColumn = 40;
    private const float HeaderHeight = 30;
    private const float BottomPad = 12;
    private const int FontSize = Ui.ProseSize;
    private const int PixelSize = 16;
    private const float Margin = 10;

    private static readonly string[] Labels =
    [
        "Child · adult (from 18) · elder", "Children grow up faster than the calendar", "House (lit = someone home)", "House count (white ok, amber/red over)", "Temple",
        "Stockpile (crates = food)", "Plaza", "Building site", "Free plot (room for a house)", "Fields (crops follow the season)", "Broke a law", "+N more here (click again: next)", "Friend · grudge · family (gold bar)",
    ];

    /// <summary>Largest icon, in pixels: catalog sprites are scaled down to fit this square.</summary>
    private const float IconBox = 20;

    private readonly SpriteCatalog _catalog;
    private readonly StyleBox _panel = UiTheme.Box("panel", "PanelContainer");
    private readonly Texture2D _open = UiTheme.Icon("open", UiTheme.Fold);
    private readonly Texture2D _closed = UiTheme.Icon("closed", UiTheme.Fold);
    private readonly Font _prose = UiTheme.ProseFont;
    private readonly Font _pixel = UiTheme.PixelFont;
    private readonly float _expandedWidth;
    private readonly float _collapsedWidth;
    private readonly string _header;
    private bool _expanded;

    public Legend(bool expanded, SpriteCatalog catalog)
    {
        _catalog = catalog;
        _expanded = expanded;
        _header = $"LEGEND ({KeyBindings.Name(KeyBindings.Legend)})";
        MouseFilter = MouseFilterEnum.Stop;
        var widest = 0f;
        foreach (var label in Labels)
        {
            widest = Mathf.Max(widest, _prose.GetStringSize(label, HorizontalAlignment.Left, -1, FontSize).X);
        }

        _collapsedWidth = Mathf.Ceil(Pad + _pixel.GetStringSize(_header, HorizontalAlignment.Left, -1, PixelSize).X + 12 + _closed.GetWidth() + Pad);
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

    /// <summary>The widest prose label, measured with the font it is drawn in (the smoke test checks it fits).</summary>
    public float WidestLabel => Labels.Max(l => _prose.GetStringSize(l, HorizontalAlignment.Left, -1, FontSize).X);

    /// <summary>Where the labels start, from the legend's left edge.</summary>
    public static float LabelLeft => Pad + IconColumn;

    public override void _Draw()
    {
        DrawStyleBox(_panel, new Rect2(Vector2.Zero, Size));
        var arrow = _expanded ? _open : _closed;
        DrawTexture(arrow, new Vector2(Size.X - Pad - arrow.GetWidth(), Mathf.Round((HeaderHeight - arrow.GetHeight()) / 2) + 2));
        DrawString(_pixel, new Vector2(Pad, 22), _header, HorizontalAlignment.Left, -1, PixelSize, Palette.Ambiguous);
        if (!_expanded)
        {
            return;
        }

        for (var i = 0; i < Labels.Length; i++)
        {
            var y = HeaderHeight + (i * Row);
            DrawIcon(i, new Vector2(Pad + 14, y + 14));
            DrawString(_prose, new Vector2(Pad + IconColumn, y + 16), Labels[i], HorizontalAlignment.Left, -1, FontSize, Palette.Text);
        }
    }

    private void Relayout()
    {
        var height = _expanded ? HeaderHeight + (Labels.Length * Row) + BottomPad : HeaderHeight + 6;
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
            case 1: Person(SpriteKeys.Man + ".0", at + new Vector2(0, 8), _catalog.People.ChildScale); break;
            case 2: House(at, Colors.White, lit: true); break;
            case 3:
                House(at, _catalog.Tint(SpriteKeys.CrowdedTint), lit: false);
                MiniBadge(at + new Vector2(7, -9), "7", MapBadges.HouseColour(7, 5));
                break;
            case 4: Sprite(SpriteKeys.Temple, at, Colors.White, IconBox * 1.6f); break;
            case 5: Sprite(SpriteKeys.Stockpile + ".4", at, Colors.White, IconBox * 1.6f); break;
            case 6:
                Sprite(SpriteKeys.Plaza[4], at, Colors.White, 16);
                Sprite(SpriteKeys.Well, at, Colors.White, 16);
                break;
            case 7: Sprite(SpriteKeys.HouseSite[1], at, Colors.White, IconBox); break;
            case 8: DrawRect(new Rect2(at + new Vector2(-8, -10), new Vector2(16, 16)), Palette.FreePlot with { A = 0.5f }, filled: false, width: 1); break;
            case 9:
                Sprite(SpriteKeys.SoilMid + ".0", at, Colors.White, 16);
                Sprite(SpriteKeys.CropBySeason[1] + ".0", at, Colors.White, 16);
                break;
            case 10: Sprite(SpriteKeys.EmoteAlert, at, Colors.White, 16); break;
            case 11: MiniBadge(at, "+N", Colors.White); break;
            case 12:
                TieLine(at + new Vector2(-14, -2), Palette.TieFriend);
                TieLine(at + new Vector2(-4, -2), Palette.TieGrudge);
                DrawRect(new Rect2(at.X + 5, at.Y - 4, 11, 6), Palette.TieMarkEdge);
                DrawRect(new Rect2(at.X + 7, at.Y - 2, 7, 2), Palette.TieFamily);
                break;
        }
    }

    private void TieLine(Vector2 from, Color colour)
    {
        DrawLine(from, from + new Vector2(8, 0), Palette.TieEdge, 5);
        DrawLine(from, from + new Vector2(8, 0), colour, 3);
    }

    /// <summary>A villager body from the catalog, feet at <paramref name="feet"/>, in its sheet colours.</summary>
    private void Person(string key, Vector2 feet, float scale)
    {
        var sprite = _catalog.Get(key);
        var s = scale * 18 / sprite.Size.Y;
        sprite.Draw(this, feet - new Vector2(sprite.Size.X * s / 2, sprite.Size.Y * s), s, Colors.White);
    }

    /// <summary>The map's badge style in small: dark pill, coloured KenPixel number (as on the map, D94).</summary>
    private void MiniBadge(Vector2 centre, string text, Color colour)
    {
        var size = MapBadges.PixelTextSize(_pixel, text, MapBadges.FontSize);
        var rect = new Rect2((centre - (size / 2) - new Vector2(3, 1)).Round(), (size + new Vector2(6, 2)).Round());
        DrawRect(rect.Grow(1), new Color(0, 0, 0, 0.9f));
        DrawRect(rect, new Color(0.08f, 0.08f, 0.1f));
        DrawString(_pixel, new Vector2(rect.Position.X + 3, rect.Position.Y + 1 + MapBadges.PixelAscent(MapBadges.FontSize)), text, HorizontalAlignment.Left, -1, MapBadges.FontSize, colour);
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
