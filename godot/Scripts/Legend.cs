using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// A small key to the shapes on the map (people by age, houses, crowded houses, temple, stockpile, plaza,
/// building site, fields, law breakers), drawn with the same <see cref="Art"/> as the map. Sized to its content;
/// the header ("Legend ▾ / ▸") or the L key collapses and expands it.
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
        "Child · adult · elder", "House (lit = someone home)", "Crowded house (badge = residents)", "Temple",
        "Stockpile (crates = food)", "Plaza", "Building site", "Free plot (room for a house)", "Fields (green = good harvest)", "Broke a law",
    ];

    private readonly float _expandedWidth;
    private readonly float _collapsedWidth;
    private readonly string _header;
    private bool _expanded;

    public Legend(bool expanded)
    {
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
        const float s = 20;
        switch (i)
        {
            case 0:
                Art.Person(this, at + new Vector2(-9, 3), s, LifeStage.Child, Sex.Female, 3, 1, 0, false, Activity.Idle, 0, false, 0);
                Art.Person(this, at + new Vector2(0, 3), s, LifeStage.Adult, Sex.Male, 4, 1, 0, false, Activity.Idle, 0, false, 0);
                Art.Person(this, at + new Vector2(9, 3), s, LifeStage.Elder, Sex.Female, 5, -1, 0, false, Activity.Idle, 0, false, 0);
                break;
            case 1: Art.House(this, at + new Vector2(0, -3), s, Art.RoofFor(1), true, 0); break;
            case 2:
                Art.House(this, at + new Vector2(0, -3), s, Art.RoofFor(2), false, 1);
                DrawCircle(at + new Vector2(8, -10), 4, Palette.Warning);
                break;
            case 3: Art.Temple(this, at + new Vector2(0, -2), s * 0.8f); break;
            case 4: Art.Stockpile(this, at + new Vector2(0, -3), s, 0.8f); break;
            case 5: DrawCircle(at + new Vector2(0, -4), 8, new Color(0.6f, 0.56f, 0.48f)); break;
            case 6: Art.ConstructionSite(this, at + new Vector2(0, -3), s, 0.5f); break;
            case 7: DrawRect(new Rect2(at + new Vector2(-8, -10), new Vector2(16, 12)), Palette.FreePlot with { A = 0.5f }, filled: false, width: 1); break;
            case 8: Art.Crops(this, new Rect2(at + new Vector2(-10, -12), new Vector2(20, 14)), s, 1.3); break;
            case 9: Art.LawBrokenIcon(this, at + new Vector2(0, 16), 22, 1); break;
        }
    }
}
