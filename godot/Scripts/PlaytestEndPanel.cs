using Godot;

namespace StopPlayingGod;

/// <summary>
/// The end-of-run playtest questions (docs/playtest-1a.md), shown beside the Verdict – never over it, never before it:
/// three 1–5 answers, each skippable, a one-line note, Save, and where the log files are (with "Open folder"). UI only:
/// it raises <see cref="SaveRequested"/> and <see cref="PlaytestTap"/> does the rest. Built once and reused.
/// </summary>
public sealed partial class PlaytestEndPanel : CanvasLayer
{
    /// <summary>Panel width at the base 1280×720 canvas: it fits right of the 720-px Verdict panel.</summary>
    public const float Width = 256;

    private static readonly string[] Questions =
    [
        "Three cards at once felt:\n1 = just stressful … 5 = stressful in a good way",
        "Checking facts in the inspector felt:\n1 = busywork … 5 = investigating",
        "When a card timed out I knew why:\n1 = never … 5 = always",
    ];

    private readonly ButtonGroup[] _groups = new ButtonGroup[3];
    private readonly Button[][] _choices = new Button[3][];
    private readonly List<Label> _labels = new();
    private PanelContainer _panel = null!;
    private LineEdit _note = null!;
    private Label _status = null!;
    private Label _folder = null!;
    private string _folderPath = string.Empty;

    /// <summary>Save was pressed: (three cards, checking, timeouts) each 1–5 or null, and the note.</summary>
    public event Action<int?, int?, int?, string>? SaveRequested;

    public bool Showing => Visible;

    public Rect2 PanelRect => _panel.GetGlobalRect();

    public override void _Ready()
    {
        Layer = 41; // just above the Verdict screen (40)
        Visible = false;
        _panel = Ui.Panel(new Color(0.12f, 0.12f, 0.16f, 0.97f), 10);
        _panel.AnchorLeft = 1;
        _panel.AnchorRight = 1;
        _panel.OffsetLeft = -Width - 8;
        _panel.OffsetRight = -8;
        _panel.OffsetTop = 8;
        AddChild(_panel);

        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 5);
        _panel.AddChild(col);
        col.AddChild(Wrapped("PLAYTEST – OPTIONAL", 12, Palette.TextDim));
        for (var q = 0; q < Questions.Length; q++)
        {
            col.AddChild(Wrapped(Questions[q], 12, Colors.White));
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 3);
            _groups[q] = new ButtonGroup { AllowUnpress = true };
            _choices[q] = new Button[5];
            for (var v = 0; v < 5; v++)
            {
                var b = new Button { Text = (v + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), ToggleMode = true, ButtonGroup = _groups[q], FocusMode = Control.FocusModeEnum.None };
                b.CustomMinimumSize = new Vector2(34, 24);
                b.TooltipText = "Press again to skip this question.";
                _choices[q][v] = b;
                row.AddChild(b);
            }

            col.AddChild(row);
        }

        _note = new LineEdit { PlaceholderText = "One line: what stood out?", MaxLength = 200 };
        _note.AddThemeFontSizeOverride("font_size", 12);
        col.AddChild(_note);
        col.AddChild(Ui.Button("Save answers", Save, "Stores your answers in the run's log and rewrites its summary."));
        _status = Wrapped(string.Empty, 11, Palette.Good);
        col.AddChild(_status);
        col.AddChild(new HSeparator());
        col.AddChild(Wrapped("Log and summary (local files only):", 11, Palette.TextDim));
        _folder = Wrapped(string.Empty, 11, Palette.TextDim);
        _folder.AutowrapMode = TextServer.AutowrapMode.Arbitrary; // a path has long runs without spaces
        col.AddChild(_folder);
        col.AddChild(Ui.Button("Open folder", () => OS.ShellOpen(_folderPath), "Opens the folder in your file manager."));
    }

    /// <summary>Shows the empty questions and the folder the run's files are in.</summary>
    public void ShowFor(string folderPath, string fileName)
    {
        _folderPath = folderPath;
        _folder.Text = $"{folderPath}\n{fileName}";
        _status.Text = "Answers are optional – skip any.";
        _note.Text = string.Empty;
        foreach (var row in _choices)
        {
            foreach (var b in row)
            {
                b.SetPressedNoSignal(false);
            }
        }

        Visible = true;
    }

    public void HidePanel() => Visible = false;

    /// <summary>Selects answers the way clicks would (the smoke test uses it; headless input does not reach the GUI).</summary>
    public void Choose(int? threeCards, int? checking, int? timeouts, string note)
    {
        int?[] values = [threeCards, checking, timeouts];
        for (var q = 0; q < 3; q++)
        {
            for (var v = 0; v < 5; v++)
            {
                _choices[q][v].SetPressedNoSignal(values[q] == v + 1);
            }
        }

        _note.Text = note;
    }

    /// <summary>Presses Save.</summary>
    public void Save()
    {
        SaveRequested?.Invoke(Selected(0), Selected(1), Selected(2), _note.Text);
        _status.Text = "Saved. You can change them and save again.";
    }

    /// <summary>True when the panel is on screen and every label shows all of its text inside the panel.</summary>
    public bool ShowsAllText()
    {
        var panel = _panel.GetGlobalRect();
        var screen = _panel.GetViewportRect().Size;
        if (panel.End.X > screen.X + 0.5f || panel.End.Y > screen.Y + 0.5f || panel.Position.X < 0 || panel.Position.Y < 0)
        {
            return false;
        }

        foreach (var label in _labels)
        {
            var breaks = TextServer.LineBreakFlag.Mandatory | (label.AutowrapMode == TextServer.AutowrapMode.Arbitrary
                ? TextServer.LineBreakFlag.GraphemeBound
                : TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive);
            var needed = label.GetThemeFont("font").GetMultilineStringSize(
                label.Text, HorizontalAlignment.Left, label.Size.X, label.GetThemeFontSize("font_size"), brkFlags: breaks);
            if (needed.X > label.Size.X + 1 || needed.Y > label.Size.Y + 1 || !panel.Encloses(label.GetGlobalRect()))
            {
                return false;
            }
        }

        return true;
    }

    private int? Selected(int question) => _groups[question].GetPressedButton() is { } b ? Array.IndexOf(_choices[question], b) + 1 : null;

    private Label Wrapped(string text, int size, Color colour)
    {
        var label = Ui.Label(text, size, colour);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(Width - 20, 0);
        _labels.Add(label);
        return label;
    }
}
