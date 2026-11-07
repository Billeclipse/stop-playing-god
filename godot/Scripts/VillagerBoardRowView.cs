using Godot;
using Spg.Core.Board;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// One pooled line of the villager board. The board keeps just enough of these for the visible rows and re-binds
/// them to whichever villagers are scrolled into view, so 600 villagers cost the same as 20. Drawn by hand (no child
/// nodes); redraws only when its row, width or selection changes.
/// </summary>
public sealed partial class VillagerBoardRowView : Control
{
    public const float Height = 22;
    private const int FontSize = 12;
    private const float BarWidth = 44;
    private const float LawColumn = 64;

    private readonly Action<int> _clicked;
    private readonly double _happyAtLeast;
    private readonly double _unhappyBelow;
    private VillagerBoardRow _row;
    private bool _selected;
    private bool _bound;

    public VillagerBoardRowView(Action<int> clicked, double happyAtLeast, double unhappyBelow)
    {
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
            : $"broke laws {_row.LawsBroken}× ({string.Join(", ", _row.LawKinds.Distinct().Select(Spg.Core.Runs.TownActionKinds.LawName))})" +
              (_row.BrokeRecently ? " – recently" : string.Empty);
        return $"{_row.FullName}, {_row.AgeYears:0} years ({_row.Stage})\nHappiness {_row.Happiness:0} · {laws}\nClick to select (then {KeyBindings.Name(KeyBindings.Smite)} to smite).";
    }

    public override void _Draw()
    {
        if (!_bound)
        {
            return;
        }

        var font = ThemeDB.FallbackFont;
        var w = Size.X;
        if (_selected)
        {
            DrawRect(new Rect2(Vector2.Zero, Size), Palette.Selection with { A = 0.16f });
        }

        // Stage dot · name (clipped) · age.
        DrawCircle(new Vector2(7, Height / 2), 3.5f, Palette.ForStage(_row.Stage));
        var nameWidth = w - 16 - 30 - BarWidth - LawColumn;
        DrawString(font, new Vector2(14, 15), _row.FullName, HorizontalAlignment.Left, nameWidth, FontSize, Colors.White);
        var ageX = 14 + nameWidth + 2;
        DrawString(font, new Vector2(ageX, 15), $"{_row.AgeYears:0}y", HorizontalAlignment.Left, 28, FontSize, Palette.TextDim);

        // Happiness bar.
        var barX = ageX + 30;
        var bar = new Rect2(barX, 7, BarWidth, 8);
        DrawRect(bar, new Color(0, 0, 0, 0.5f));
        DrawRect(new Rect2(bar.Position, new Vector2(BarWidth * (float)Math.Clamp(_row.Happiness / 100, 0, 1), bar.Size.Y)), HappinessColour(_row.Happiness, _happyAtLeast, _unhappyBelow));

        // Breaks: count + one initial per law kind, and a marker if recent.
        if (_row.LawsBroken > 0)
        {
            var x = barX + BarWidth + 6;
            DrawString(font, new Vector2(x, 15), _row.LawsBroken.ToString(), HorizontalAlignment.Left, 24, FontSize, Palette.Warning);
            x += 22;
            foreach (var law in Enum.GetValues<LawId>())
            {
                if (Contains(_row.LawKinds, law))
                {
                    DrawString(font, new Vector2(x, 15), Initial(law), HorizontalAlignment.Left, 10, 10, Palette.LawBroken);
                    x += 8;
                }
            }

            if (_row.BrokeRecently)
            {
                DrawCircle(new Vector2(w - 6, Height / 2), 3.5f, Palette.LawBroken);
            }
        }
    }

    /// <summary>Same colours as the rest of the UI and the same bands as the board's summary: green, yellow, red.</summary>
    public static Color HappinessColour(double happiness, double happyAtLeast, double unhappyBelow) =>
        happiness >= happyAtLeast ? Palette.Good : happiness >= unhappyBelow ? Palette.Ambiguous : Palette.Warning;

    public static string Initial(LawId law) => law switch
    {
        LawId.LimitOfChildren => "C",
        LawId.NoStealing => "S",
        LawId.RestDay => "R",
        LawId.Worship => "W",
        _ => "?",
    };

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
