using Godot;
using Spg.Core.Judgment;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Text;

namespace StopPlayingGod;

/// <summary>
/// Shown only after a run ends. The ending takes its time (F1): a pause on the empty valley, the lines one by one, then the
/// outcome and title with their own look, run stats and "Begin a new world" – under 12 seconds, and a click or key skips
/// to the end. In the theme's Verdict panel; the title is KenPixel at 32 px (4 × its grid), everything that is read as sentences stays in prose (D94).
/// </summary>
public sealed partial class VerdictScreen : CanvasLayer
{
    private const float ValleySeconds = 2;
    private const float FirstLineSeconds = 0.6f;
    private const float LineSeconds = 0.75f;

    /// <summary>How long the outcome takes to settle: a Win dawns, a Lose hits, an Ambiguous wavers between the two.</summary>
    private const float OutcomeSeconds = 1.2f;
    private const float ShakePixels = 14;
    private const float WaversPerSecond = 5;
    private const int IconScale = 3;

    /// <summary>Where the outcome's icon comes from (set before it enters the tree).</summary>
    public required SpriteCatalog Catalog { get; init; }

    private Stage _stage;
    private float _elapsed;
    private float _scale = 1;
    private RunSummary _summary = null!;
    private ColorRect _backdrop = null!;
    private Label _against = null!;
    private Label _for = null!;
    private Control _icon = null!;
    private SpriteSet _iconSprite = null!;
    private VBoxContainer _result = null!;
    private Control _rest = null!;
    private Color _colour;
    private Color _tint;
    private readonly List<Label> _lines = new();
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
    public IEnumerable<Label> TextLabels => new[] { _outcome, _title, _against, _for, _stats }.Concat(_reasonLines.Where(l => l.Visible));

    public event Action? NewWorldRequested;

    /// <summary>The valley has lain still long enough: fade to the Verdict and call <see cref="Open"/>.</summary>
    public event Action? ValleyOver;

    /// <summary>Everything is on screen (or was skipped to).</summary>
    public event Action? Completed;

    public bool Showing => Visible;

    /// <summary>The whole Verdict is on screen.</summary>
    public bool Complete => _stage == Stage.Complete;

    /// <summary>Lines already shown, of <see cref="LineCount"/>.</summary>
    public int LinesShown => _lines.Count(l => l.Modulate.A >= 1);

    public int LineCount => _lines.Count;

    /// <summary>From the end of a run to the whole Verdict at normal speed, with a fade of <paramref name="fade"/> seconds.</summary>
    public static float TotalSeconds(int lines, float fade) => ValleySeconds + fade + FirstLineSeconds + (lines * LineSeconds) + OutcomeSeconds;

    private enum Stage
    {
        Hidden,
        Valley,
        Fading,
        Lines,
        Complete,
    }

    public Verdict? Current { get; private set; }

    /// <summary>Screen rectangle of the Verdict's panel (the playtest panel beside it must not cover it).</summary>
    public Rect2 PanelRect => _panel.GetGlobalRect();

    public override void _Ready()
    {
        Layer = 40;
        Visible = false;

        var backdrop = new ColorRect { Color = Backdrop };
        _backdrop = backdrop;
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
        _title = Ui.Pixel(colour: Palette.Text);
        _title.AddThemeFontSizeOverride("font_size", TitleSize);
        _title.CustomMinimumSize = new Vector2(TitleWidth, 0);
        _title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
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

        _against = ClosingLine();
        _for = ClosingLine();
        col.AddChild(new HSeparator());
        _result = new VBoxContainer();
        col.AddChild(_result);
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 12);
        _iconSprite = Catalog.Get(EmoteKinds.Key(EmoteKind.Heart));
        _icon = new Control { TextureFilter = CanvasItem.TextureFilterEnum.Nearest, CustomMinimumSize = _iconSprite.Size * IconScale };
        _icon.Draw += () => _iconSprite.Draw(_icon, Vector2.Zero, IconScale, Colors.White);
        head.AddChild(_icon);
        _outcome = Ui.Label(size: 20);
        _outcome.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        head.AddChild(_outcome);
        _result.AddChild(head);
        _result.AddChild(_title);
        var rest = new VBoxContainer();
        rest.AddThemeConstantOverride("separation", 12);
        col.AddChild(rest);
        _rest = rest;
        rest.AddChild(new HSeparator());
        _stats = Ui.Label(colour: Palette.TextDim);
        _stats.CustomMinimumSize = new Vector2(TitleWidth, 0);
        _stats.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        rest.AddChild(_stats);

        var button = Ui.Button("Begin a new world", () => NewWorldRequested?.Invoke());
        button.CustomMinimumSize = new Vector2(0, 40);
        rest.AddChild(button);
    }

    /// <summary>The run is over: first the valley lies there for a moment. <paramref name="scale"/> shortens every wait (tests).</summary>
    public void Begin(Verdict verdict, RunSummary summary, float scale)
    {
        Current = verdict;
        _summary = summary;
        _scale = Mathf.Max(0.001f, scale);
        _elapsed = 0;
        _stage = Stage.Valley;
    }

    public override void _Process(double delta)
    {
        _elapsed += (float)delta / _scale;
        if (_stage == Stage.Valley && _elapsed >= ValleySeconds)
        {
            _stage = Stage.Fading;
            ValleyOver?.Invoke();
        }
        else if (_stage == Stage.Lines)
        {
            Reveal(_elapsed);
        }
    }

    /// <summary>A click or key during the ending skips to its end.</summary>
    public override void _Input(InputEvent @event)
    {
        if (_stage is Stage.Hidden or Stage.Complete || @event is not (InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } or InputEventKey { Pressed: true, Echo: false }))
        {
            return;
        }

        Open();
        Reveal(float.MaxValue);
        GetViewport().SetInputAsHandled();
    }

    /// <summary>The screen is white: the Verdict stands behind it, its lines still to come.</summary>
    public void Open()
    {
        if (_stage is not (Stage.Valley or Stage.Fading))
        {
            return; // skipped already, or a new world has begun
        }

        Fill(Current!, _summary);
        _stage = Stage.Lines;
        _elapsed = 0;
        Visible = true;
        Reveal(0);
    }

    /// <summary>Lines by the clock, then the outcome settles in its own way. Nothing moves the layout: hidden parts are only transparent.</summary>
    private void Reveal(float seconds)
    {
        for (var i = 0; i < _lines.Count; i++)
        {
            _lines[i].Modulate = Shown(Mathf.Clamp((seconds - FirstLineSeconds - (i * LineSeconds)) / (LineSeconds / 2), 0, 1));
        }

        var at = Mathf.Clamp((seconds - FirstLineSeconds - (_lines.Count * LineSeconds)) / OutcomeSeconds, 0, 1);
        var hits = Current!.Outcome == VerdictOutcome.Lose;
        _result.Modulate = Shown(hits && at > 0 ? 1 : at);
        _title.Position = _title.Position with { X = hits && at > 0 ? ShakePixels * (1 - at) * Mathf.Sin(at * 40) : 0 };
        var wavering = Current.Outcome == VerdictOutcome.Ambiguous && at < 1;
        _outcome.Modulate = !wavering ? _colour : (int)(at * OutcomeSeconds * WaversPerSecond) % 2 == 0 ? Palette.Good : Palette.Warning;
        _backdrop.Color = Backdrop.Lerp(_tint, at);
        _rest.Modulate = Shown(at >= 1 ? 1 : 0);
        _rest.ProcessMode = at >= 1 ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled; // no button before it is seen
        if (at >= 1)
        {
            _stage = Stage.Complete;
            Completed?.Invoke();
        }
    }

    private void SetIcon(EmoteKind kind)
    {
        _iconSprite = Catalog.Get(EmoteKinds.Key(kind));
        _icon.QueueRedraw();
    }

    private static Color Shown(float alpha) => new(1, 1, 1, alpha);

    private Label ClosingLine()
    {
        var label = Ui.Label(string.Empty, 16, Palette.TextDim);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(TitleWidth, 0);
        _reasons.AddChild(label);
        return label;
    }

    /// <summary>The backdrop takes this much of the outcome's colour.</summary>
    private const float BackdropTint = 0.16f;

    private static readonly Color Backdrop = new(0.03f, 0.03f, 0.05f, 0.94f);

    private void Fill(Verdict verdict, RunSummary summary)
    {
        (_outcome.Text, _colour, var icon) = verdict.Outcome switch
        {
            VerdictOutcome.Win => ("WIN – you were judged worthy", Palette.Good, EmoteKind.Heart),
            VerdictOutcome.Lose => ("LOSE – you were found wanting", Palette.Warning, EmoteKind.Anger),
            _ => ("AMBIGUOUS – the heavens are undecided", Palette.Ambiguous, EmoteKind.Gossip),
        };
        _tint = (_colour * BackdropTint) with { A = Backdrop.A };
        _outcome.AddThemeColorOverride("font_color", Colors.White); // coloured by Modulate, which may waver without a new theme box
        SetIcon(icon);
        _title.Text = verdict.Title.ToUpperInvariant();

        for (var i = 0; i < _reasonLines.Length; i++)
        {
            var has = i < verdict.Reasons.Count;
            _reasonLines[i].Text = has ? "•  " + verdict.Reasons[i] : string.Empty;
            _reasonLines[i].Visible = has;
        }

        _against.Text = verdict.Against;
        _for.Text = verdict.For;
        _lines.Clear();
        _lines.AddRange(_reasonLines.Where(l => l.Visible));
        _lines.Add(_against);
        _lines.Add(_for);

        var smitten = summary.DeathsByCause.GetValueOrDefault(DeathCause.Smitten);
        _stats.Text =
            $"{summary.Years:0.0} years  ·  peak population {summary.PeakPopulation}  ·  {summary.PopulationAtEnd} alive at the end\n" +
            $"{summary.Births} born  ·  {summary.Deaths - summary.DeathsByCause.GetValueOrDefault(DeathCause.Reset)} died before the end ({smitten} by your hand)  ·  " +
            $"{Counted.Of(summary.LawsBroken, "law", "laws")} broken  ·  {Counted.Of(summary.DivineActs, "divine act", "divine acts")}  ·  peak chaos {summary.PeakChaos:0}\n" +
            $"Seed {summary.Seed}  ·  {(summary.EndReason == RunEndReason.Reset ? "ended by THE RESET" : "the town died out")}";
    }

    public void HideVerdict()
    {
        _stage = Stage.Hidden;
        Visible = false;
        Current = null;
    }
}
