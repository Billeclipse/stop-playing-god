using Godot;
using Spg.Core.Judgment;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Text;

namespace StopPlayingGod;

/// <summary>
/// Shown only after a run ends: outcome, title, the reasons, run stats and "Begin a new world". In the theme's Verdict
/// panel; the title is KenPixel at 32 px (4 × its grid), everything that is read as sentences stays in prose (D94).
/// </summary>
public sealed partial class VerdictScreen : CanvasLayer
{
    private Label _outcome = null!;
    private Label _title = null!;
    private readonly Label[] _reasonLines = new Label[8];
    private VBoxContainer _reasons = null!;
    private Label _stats = null!;
    private PanelContainer _panel = null!;

    /// <summary>KenPixel size of the Verdict's title (4 × the font's 8 px grid: crisp at 720p and 1080p).</summary>
    public const int TitleSize = 32;

    /// <summary>Width of the Verdict's text column; every title from verdict.json fits it on one line (smoke test).</summary>
    public const int TitleWidth = 660;

    /// <summary>The labels whose text must fit (the smoke test measures them).</summary>
    public IEnumerable<Label> TextLabels => new[] { _outcome, _title, _stats }.Concat(_reasonLines.Where(l => l.Visible));

    public event Action? NewWorldRequested;

    public bool Showing => Visible;

    public Verdict? Current { get; private set; }

    /// <summary>Screen rectangle of the Verdict's panel (the playtest panel beside it must not cover it).</summary>
    public Rect2 PanelRect => _panel.GetGlobalRect();

    public override void _Ready()
    {
        Layer = 40;
        Visible = false;

        var backdrop = new ColorRect { Color = new Color(0.03f, 0.03f, 0.05f, 0.94f) };
        backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(backdrop);

        var centre = new CenterContainer();
        centre.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(centre);

        var panel = Ui.Panel(UiTheme.VerdictPanel);
        panel.CustomMinimumSize = new Vector2(720, 0);
        centre.AddChild(panel);
        _panel = panel;

        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 12);
        panel.AddChild(col);

        col.AddChild(Ui.Heading("The Verdict"));
        _outcome = Ui.Label(size: 20);
        col.AddChild(_outcome);
        _title = Ui.Pixel(colour: Palette.Text);
        _title.AddThemeFontSizeOverride("font_size", TitleSize);
        _title.CustomMinimumSize = new Vector2(TitleWidth, 0);
        _title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        col.AddChild(_title);
        col.AddChild(new HSeparator());
        _reasons = new VBoxContainer();
        _reasons.AddThemeConstantOverride("separation", 6);
        col.AddChild(_reasons);
        for (var i = 0; i < _reasonLines.Length; i++)
        {
            var label = Ui.Label(string.Empty, 16);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(TitleWidth, 0);
            _reasons.AddChild(label);
            _reasonLines[i] = label;
        }
        col.AddChild(new HSeparator());
        _stats = Ui.Label(colour: Palette.TextDim);
        _stats.CustomMinimumSize = new Vector2(TitleWidth, 0);
        _stats.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        col.AddChild(_stats);

        var button = Ui.Button("Begin a new world", () => NewWorldRequested?.Invoke());
        button.CustomMinimumSize = new Vector2(0, 40);
        col.AddChild(button);
    }

    public void ShowVerdict(Verdict verdict, RunSummary summary)
    {
        Current = verdict;
        (_outcome.Text, var colour) = verdict.Outcome switch
        {
            VerdictOutcome.Win => ("WIN – you were judged worthy", Palette.Good),
            VerdictOutcome.Lose => ("LOSE – you were found wanting", Palette.Warning),
            _ => ("AMBIGUOUS – the heavens are undecided", Palette.Ambiguous),
        };
        _outcome.AddThemeColorOverride("font_color", colour);
        _title.Text = verdict.Title.ToUpperInvariant();

        for (var i = 0; i < _reasonLines.Length; i++)
        {
            var has = i < verdict.Reasons.Count;
            _reasonLines[i].Text = has ? "•  " + verdict.Reasons[i] : string.Empty;
            _reasonLines[i].Visible = has;
        }

        var smitten = summary.DeathsByCause.GetValueOrDefault(DeathCause.Smitten);
        _stats.Text =
            $"{summary.Years:0.0} years  ·  peak population {summary.PeakPopulation}  ·  {summary.PopulationAtEnd} alive at the end\n" +
            $"{summary.Births} born  ·  {summary.Deaths - summary.DeathsByCause.GetValueOrDefault(DeathCause.Reset)} died before the end ({smitten} by your hand)  ·  " +
            $"{Counted.Of(summary.LawsBroken, "law", "laws")} broken  ·  {Counted.Of(summary.DivineActs, "divine act", "divine acts")}  ·  peak chaos {summary.PeakChaos:0}\n" +
            $"Seed {summary.Seed}  ·  {(summary.EndReason == RunEndReason.Reset ? "ended by THE RESET" : "the town died out")}";
        Visible = true;
    }

    public void HideVerdict()
    {
        Visible = false;
        Current = null;
    }
}
