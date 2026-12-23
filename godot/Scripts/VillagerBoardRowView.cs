using Godot;
using Spg.Core.Board;
using Spg.Core.Config;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Text;

namespace StopPlayingGod;

/// <summary>
/// One pooled line of the villager board. The board keeps just enough of these for the visible rows and re-binds
/// them to whichever villagers are scrolled into view, so 600 villagers cost the same as 20. Drawn by hand (no child
/// nodes); redraws only when its row, width, hover or selection changes. Prose at 14 px; the hover and selection
/// backgrounds are the theme's <c>BoardRow</c> boxes (D94). A name too long for its column ends in "…" (the tooltip
/// has it whole); the shortened text is made when the row is bound or resized, never per frame.
/// </summary>
public sealed partial class VillagerBoardRowView : Control
{
    public const float Height = 24;
    private const int FontSize = Ui.ProseSize;
    private const float BarWidth = 44;
    private const float TiesColumn = 30;

    /// <summary>The count, one letter per law and the "recent" dot, side by side (QA B04).</summary>
    private const float LawColumn = 88;
    private const float LetterStep = 11;
    private const float DotRadius = 3.5f;
    private const float RoleRoom = 14;
    private const float Baseline = 17;

    private readonly Action<int> _clicked;
    private readonly double _happyAtLeast;
    private readonly double _unhappyBelow;
    private readonly LawsConfig _laws;
    private VillagerBoardRow _row;
    private bool _selected;
    private bool _bound;
    private bool _hovered;
    private string _shownName = string.Empty;
    private float _nameRoom = -1;
    private readonly StyleBox _normal = UiTheme.Box("normal", UiTheme.BoardRow);
    private readonly StyleBox _hover = UiTheme.Box("hover", UiTheme.BoardRow);
    private readonly StyleBox _selectedBox = UiTheme.Box("selected", UiTheme.BoardRow);
    private readonly Font _font = UiTheme.ProseFont;

    public VillagerBoardRowView(Action<int> clicked, double happyAtLeast, double unhappyBelow, LawsConfig laws)
    {
        _laws = laws;
        _clicked = clicked;
        _happyAtLeast = happyAtLeast;
        _unhappyBelow = unhappyBelow;
        MouseFilter = MouseFilterEnum.Stop;
        CustomMinimumSize = new Vector2(0, Height);
    }

    /// <summary>The villager this line shows, or null if it is unused.</summary>
    public int? VillagerId => _bound ? _row.Id : null;

    public void Bind(in VillagerBoardRow row, bool selected)
    {
        if (_bound && _selected == selected && _row == row)
        {
            return;
        }

        if (!_bound || _row.FullName != row.FullName || Role(_row) != Role(row))
        {
            _nameRoom = -1;
        }

        _row = row;
        _selected = selected;
        _bound = true;
        Visible = true;
        QueueRedraw();
    }

    public void Unbind()
    {
        if (_bound)
        {
            _bound = false;
            Visible = false;
        }
    }

    /// <summary>The name as drawn (shortened with "…" if the column is too narrow).</summary>
    public string ShownName => _shownName;

    /// <summary>Room for the name at the current width.</summary>
    public float NameRoom => NameColumn - (Role(_row).Length > 0 ? RoleRoom : 0);

    /// <summary>Where the law letters end with every law broken, and where the "recent" dot begins (the smoke test compares them).</summary>
    public (float LettersEnd, float DotStart) LawEnds
    {
        get
        {
            var last = _laws.Definitions.Count - 1;
            var widest = _laws.Definitions.Max(d => _font.GetStringSize(d.Initial, HorizontalAlignment.Left, -1, FontSize).X);
            return (LettersX + (last * LetterStep) + widest, DotX - DotRadius);
        }
    }

    private float LettersX => Size.X - LawColumn + 6 + 22;

    private float DotX => Size.X - 6;

    private float NameColumn => Size.X - 16 - 30 - TiesColumn - BarWidth - LawColumn;

    /// <summary>The marker behind the name: R for a ringleader, P for the prophet (who may be both: then the prophet).</summary>
    private static string Role(in VillagerBoardRow row) => row.IsProphet ? "P" : row.IsRingleader ? "R" : string.Empty;

    public override void _Notification(int what)
    {
        if (what is (int)NotificationMouseEnter or (int)NotificationMouseExit)
        {
            _hovered = what == NotificationMouseEnter;
            QueueRedraw();
        }
        else if (what == NotificationResized)
        {
            _nameRoom = -1;
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (_bound && @event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            Activate();
            AcceptEvent();
        }
    }

    /// <summary>
    /// What a click on the row does: report its villager to the board. The mouse handler above calls exactly this, and
    /// the headless smoke test calls it directly (simulated mouse events don't reach the GUI headless).
    /// </summary>
    public void Activate()
    {
        if (_bound)
        {
            _clicked(_row.Id);
        }
    }

    public override string _GetTooltip(Vector2 atPosition)
    {
        if (!_bound)
        {
            return string.Empty;
        }

        var laws = _row.LawsBroken == 0
            ? "has never broken a law"
            : $"broke laws {_row.LawsBroken}× ({string.Join(", ", _row.LawKinds.Distinct().Select(law => _laws.Get(law).Name))})" +
              (_row.BrokeRecently ? " – this year" : string.Empty);
        return $"{_row.FullName}, {Counted.Of(Math.Floor(_row.AgeYears), "year", "years")} ({_row.Stage}){(_row.IsProphet ? "\nP: the prophet, who speaks in your name" : string.Empty)}{(_row.IsRingleader ? "\nR: a ringleader, who turns friends against your laws" : string.Empty)}\nHappiness {_row.Happiness:0} · {Counted.Of(_row.Friends, "friend", "friends")}, {Counted.Of(_row.Grudges, "grudge", "grudges")}\n{laws}\nClick to select (then {KeyBindings.Name(KeyBindings.Smite)} to smite).";
    }

    public override void _Draw()
    {
        if (!_bound)
        {
            return;
        }

        var font = _font;
        DrawStyleBox(_selected ? _selectedBox : _hovered ? _hover : _normal, new Rect2(Vector2.Zero, Size));

        // Stage dot · name (shortened to fit) · age.
        DrawCircle(new Vector2(8, Height / 2), 3.5f, Palette.ForStage(_row.Stage));
        var nameWidth = NameRoom;
        if (_nameRoom != nameWidth)
        {
            _nameRoom = nameWidth;
            _shownName = Fit(font, _row.FullName, nameWidth);
        }

        DrawString(font, new Vector2(16, Baseline), _shownName, HorizontalAlignment.Left, -1, FontSize, _selected ? Colors.Black : Palette.Text);
        var ageX = 16 + NameColumn;
        if (Role(_row) is { Length: > 0 } role)
        {
            DrawString(font, new Vector2(ageX - RoleRoom + 1, Baseline), role, HorizontalAlignment.Left, -1, FontSize, _selected ? Colors.Black : _row.IsProphet ? Palette.Ambiguous : Palette.Warning);
        }

        DrawString(font, new Vector2(ageX, Baseline), $"{Math.Floor(_row.AgeYears):0}y", HorizontalAlignment.Left, -1, FontSize, _selected ? new Color(0.2f, 0.15f, 0.1f) : Palette.TextDim);

        // Ties: friends in green, grudges in red (the colours of the lines on the map).
        var tiesX = ageX + 30;
        DrawString(font, new Vector2(tiesX, Baseline), _row.Friends.ToString(), HorizontalAlignment.Left, -1, FontSize, Palette.TieFriend);
        if (_row.Grudges > 0)
        {
            DrawString(font, new Vector2(tiesX + 13, Baseline), _row.Grudges.ToString(), HorizontalAlignment.Left, -1, FontSize, Palette.TieGrudge);
        }

        // Happiness bar.
        var barX = tiesX + TiesColumn;
        var bar = new Rect2(barX, 8, BarWidth, 8);
        DrawRect(bar.Grow(1), new Color(0, 0, 0, 0.6f));
        DrawRect(new Rect2(bar.Position, new Vector2(BarWidth * (float)Math.Clamp(_row.Happiness / 100, 0, 1), bar.Size.Y)), HappinessColour(_row.Happiness, _happyAtLeast, _unhappyBelow));

        // Breaks: count + one initial per law kind, and a marker if recent.
        if (_row.LawsBroken > 0)
        {
            var x = barX + BarWidth + 6;
            DrawString(font, new Vector2(x, Baseline), _row.LawsBroken.ToString(), HorizontalAlignment.Left, -1, FontSize, Palette.Warning);
            x = LettersX;
            for (var i = 0; i < _laws.Definitions.Count; i++)
            {
                var law = _laws.Definitions[i];
                if (Contains(_row.LawKinds, law.Id))
                {
                    DrawString(font, new Vector2(x, Baseline), law.Initial, HorizontalAlignment.Left, -1, FontSize, Palette.LawBroken);
                    x += LetterStep;
                }
            }

            if (_row.BrokeRecently)
            {
                DrawCircle(new Vector2(DotX, Height / 2), DotRadius, Palette.LawBroken);
            }
        }
    }

    /// <summary>The text, shortened with "…" until it fits <paramref name="room"/> pixels (made at bind time only).</summary>
    public static string Fit(Font font, string text, float room)
    {
        if (font.GetStringSize(text, HorizontalAlignment.Left, -1, FontSize).X <= room)
        {
            return text;
        }

        for (var n = text.Length - 1; n > 0; n--)
        {
            var shorter = text[..n].TrimEnd() + "…";
            if (font.GetStringSize(shorter, HorizontalAlignment.Left, -1, FontSize).X <= room)
            {
                return shorter;
            }
        }

        return "…";
    }

    /// <summary>Same colours as the rest of the UI and the same bands as the board's summary: green, yellow, red.</summary>
    public static Color HappinessColour(double happiness, double happyAtLeast, double unhappyBelow) =>
        happiness >= happyAtLeast ? Palette.Good : happiness >= unhappyBelow ? Palette.Ambiguous : Palette.Warning;

    private static bool Contains(IReadOnlyList<LawId> kinds, LawId law)
    {
        for (var i = 0; i < kinds.Count; i++)
        {
            if (kinds[i] == law)
            {
                return true;
            }
        }

        return false;
    }
}
