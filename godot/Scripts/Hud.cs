using Godot;
using Spg.Core;
using Spg.Core.Config;
using Spg.Core.Demands;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Text;
using Spg.Core.World;

namespace StopPlayingGod;

/// <summary>
/// The in-play HUD: town stats, chaos meter, clock + speed, laws, powers, villager inspector and event feed.
/// It only *shows* state and raises intents; <see cref="Main"/> turns intents into Core commands.
/// Never shows the Verdict score (pillar 2).
/// </summary>
public sealed partial class Hud : CanvasLayer
{
    private readonly Dictionary<LawId, CheckButton> _lawButtons = new();
    private readonly Dictionary<LawId, Label> _lawLines = new();
    private LawBreakTally? _tally;
    private Simulation? _tallySim;
    private long _tallyTick;
    private readonly Dictionary<double, Button> _speedButtons = new();
    private Legend _legend = null!;
    private bool _legendExpandedLast = true;
    private Label _population = null!;
    private Label _plots = null!;
    private Label _food = null!;
    private Label _foodNote = null!;
    private Label _power = null!;
    private ProgressBar _powerBar = null!;
    private Label _chaosLabel = null!;
    private ProgressBar _chaosBar = null!;
    private readonly StyleBox[] _chaosBands = new StyleBox[4];
    private int _chaosBand = -1;
    private bool _chaosLostShown;
    private Label _year = null!;
    private Label _clock = null!;
    private double _speedShown = double.NaN;
    private Label _inspector = null!;
    private ScrollContainer _sideScroll = null!;
    private Button _bless = null!;
    private Button _smite = null!;
    private Button _inspire = null!;
    private Button _reset = null!;
    private double _resetArmedUntil;
    private bool _oneShown;
    private readonly Dictionary<Control, string> _heardTooltips = new();
    private Held _showingHeld;
    private Label _rec = null!;

    /// <summary>What the god is told when a lost town ignores them (Core rejects the command with the same words).</summary>
    public const string NoLongerHeard = Simulation.NoLongerHeard;

    public event Action<double>? SpeedChosen;

    public event Action<LawId, bool>? LawToggled;

    public event Action<bool>? BlessRequested;

    public event Action? SmiteRequested;

    public event Action<bool>? InspireRequested;

    public event Action? ResetRequested;

    /// <summary>The god pressed an option on a demand card: (demand id, option id).</summary>
    public event Action<int, string>? AnswerRequested;

    /// <summary>A villager was picked on the board (select them like a click on the map).</summary>
    public event Action<int>? VillagerChosen;

    /// <summary>A card's Find picked the villager it is about (select them like a click on the map).</summary>
    public event Action<int>? SubjectFound;

    /// <summary>The villager board was opened (true) or closed.</summary>
    public event Action<bool>? BoardToggled;

    /// <summary>Shows the small "REC" label in the top bar while the local playtest log records (D88).</summary>
    public bool Recording
    {
        get => _rec.Visible;
        set => _rec.Visible = value;
    }

    /// <summary>The REC label (the smoke test checks it is shown while recording).</summary>
    public Label RecLabel => _rec;

    public bool LegendExpanded => _legend.Expanded;

    /// <summary>The map legend, for tests that measure it.</summary>
    public Legend Legend => _legend;

    /// <summary>Screen rectangle of the legend (the smoke test checks the board stays clear of it).</summary>
    public Rect2 LegendRect => _legend.GetGlobalRect();

    /// <summary>True when no power or law button can be pressed (paused or lost); THE RESET is not one of them.</summary>
    public bool PowersHeld => _bless.Disabled && _inspire.Disabled && _smite.Disabled && _lawButtons.Values.All(b => b.Disabled);

    /// <summary>"k of n" when the selected villager stands in a capped crowd (Main sets it before <see cref="Refresh"/>).</summary>
    public (int K, int N)? CrowdPosition { get; set; }

    /// <summary>What the inspector shows right now (the smoke test reads it).</summary>
    public string InspectorText => _inspector.Text;

    /// <summary>
    /// True if the inspector says <paramref name="fact"/> and all of it is above the fold: readable with the side panel
    /// scrolled to its top, even below the line about a crowd (the smoke test checks the cards' deciding facts with it).
    /// </summary>
    public bool InspectorShows(string fact)
    {
        var at = _inspector.Text.IndexOf(fact, StringComparison.Ordinal);
        if (at < 0)
        {
            return false;
        }

        var bottom = _inspector.GlobalPosition.Y + _sideScroll.ScrollVertical + _inspector.GetCharacterBounds(at + fact.TrimEnd().Length - 1).End.Y;
        return bottom + (CrowdPosition is null ? _inspector.GetLineHeight() : 0) <= _sideScroll.GetGlobalRect().End.Y;
    }

    /// <summary>The villager board (collapsed to a tab until opened).</summary>
    public VillagerBoardPanel Board { get; private set; } = null!;

    /// <summary>The open demands: three fixed slots along the bottom, below the map.</summary>
    public DemandRail Rail { get; private set; } = null!;

    public EventFeed Feed { get; private set; } = null!;

    /// <summary>The top bar; the smoke test checks that its minimum width fits a 1280-wide viewport.</summary>
    public Control TopBar { get; private set; } = null!;

    /// <summary>The title and REC row at the head of the side panel (moved out of the top bar to make room, D94).</summary>
    public Control TitleRow { get; private set; } = null!;

    /// <summary>"v0.3.0 · aab2be8": a tester must be able to say which build they played.</summary>
    public Label VersionLabel { get; private set; } = null!;

    /// <summary>The power and law buttons and THE RESET (the smoke test checks that disabled ones look disabled).</summary>
    /// <summary>The Bless button (tests hover it to check the tooltip window, B01/B08).</summary>
    public Button BlessButton => _bless;

    public IEnumerable<BaseButton> PowerButtons => _lawButtons.Values.Cast<BaseButton>().Append(_bless).Append(_smite).Append(_inspire).Append(_reset);

    /// <summary>Balance data the HUD describes (costs, durations, thresholds). Set before the HUD enters the tree.</summary>
    public GameConfig Config { get; set; } = null!;

    /// <summary>The art the legend draws its world items from (the same catalog as the map). Set before the HUD enters the tree.</summary>
    public SpriteCatalog Catalog { get; set; } = null!;

    public const float SidePanelWidth = 300;
    public const float TopBarHeight = 44;
    private const int VersionSize = 11;

    public override void _Ready()
    {
        Layer = 10;
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        TopBar = BuildTopBar();
        root.AddChild(TopBar);
        root.AddChild(BuildSidePanel());

        _legend = new Legend(UiSettings.LegendStartsExpanded(), Catalog) { Name = "Legend" };
        root.AddChild(_legend);
        _legendExpandedLast = !_legend.Expanded;

        Board = new VillagerBoardPanel(Config.Presentation, Config.Laws) { Name = "VillagerBoard" };
        Board.VillagerChosen += id => VillagerChosen?.Invoke(id);
        Board.ExpandedChanged += open => BoardToggled?.Invoke(open);
        root.AddChild(Board);

        Rail = new DemandRail();
        Rail.AnswerRequested += (id, option) => AnswerRequested?.Invoke(id, option);
        Rail.SubjectChosen += id => SubjectFound?.Invoke(id);
        root.AddChild(Rail);
        Board.SetBottomInset(DemandRail.Height + _legend.CustomMinimumSize.Y + 20);
    }

    /// <summary>Under each active law what it gives and who kept it this year (F1, D134): the red "!"s alone made laws look all bad.</summary>
    private void ShowLawLines(Simulation sim)
    {
        if (_tallySim != sim)
        {
            _tallySim = sim;
            _tally = new LawBreakTally(sim.Context);
            _tallyTick = -1;
        }

        if (_tallyTick == sim.State.Tick)
        {
            return;
        }

        _tallyTick = sim.State.Tick;
        foreach (var definition in Config.Laws.Definitions)
        {
            var line = _lawLines[definition.Id];
            line.Visible = sim.State.IsLawActive(definition.Id);
            if (line.Visible)
            {
                SetText(line, LawLine(definition.Benefit, _tally!.ThisYear(definition.Id), sim.State.Population));
            }
        }
    }

    /// <summary>"Less theft. 62 of 74 kept it this year.": who keeps a law says more than who breaks it (D134).</summary>
    public static string LawLine(string benefit, int broke, int people) =>
        broke == 0 ? $"{benefit} Everyone kept it this year." : $"{benefit} {Number(people - broke)} of {Number(people)} kept it this year.";

    /// <summary>The line under an active law (shown only then).</summary>
    public Label LawLineOf(LawId law) => _lawLines[law];

    public void ToggleBoard() => Board.Expanded = !Board.Expanded;

    public void ToggleLegend() => _legend.Expanded = !_legend.Expanded;

    /// <summary>
    /// True if <paramref name="screenPoint"/> is over a HUD overlay that keeps the mouse from the map: the legend or the
    /// villager board. (The demand rail is not over the map at all – the map ends above it.)
    /// </summary>
    public bool IsOverOverlay(Vector2 screenPoint) =>
        _legend.GetGlobalRect().HasPoint(screenPoint) || Board.GetGlobalRect().HasPoint(screenPoint) || Rail.GetGlobalRect().HasPoint(screenPoint);

    /// <summary>
    /// Updates every widget from Core state. Called every frame, so it only touches a widget when its value
    /// actually changed and never creates Godot objects (the chaos bar's style box is cached and recoloured).
    /// </summary>
    public void Refresh(Simulation sim, double speed, Villager? selected)
    {
        var s = sim.State;
        var season = sim.Clock.Season(s.Tick, sim.Config.Work.HarvestSeasonAmplitude);
        var amplitude = sim.Config.Work.HarvestSeasonAmplitude;
        var harvest = season > 1 + (amplitude / 2) ? " (good harvest)" : season < 1 - (amplitude / 2) ? " (lean)" : string.Empty;
        // Two of the cards' deciding facts live here: room for strangers is plots left and food a head (design-v0.2 §2.5).
        SetText(_population, Number(s.Population));
        SetText(_plots, $"· {Counted.Of(DemandFacts.FreePlots(sim.Context), "plot", "plots")} left");
        SetText(_food, Number(s.Food));
        SetText(_foodNote, $"· {DemandFacts.FoodPerHead(s):0.0} a head{harvest}");
        SetText(_power, Number(s.DivinePower));
        SetValue(_powerBar, Math.Round(s.DivinePower));
        SetValue(_chaosBar, Math.Round(s.Chaos));
        SetText(_chaosLabel, s.TownLost ? LostText : Number(s.Chaos));
        if (_chaosLostShown != s.TownLost)
        {
            _chaosLostShown = s.TownLost;
            _chaosLabel.AddThemeColorOverride("font_color", s.TownLost ? Palette.Warning : Palette.Text);
            _chaosBar.Visible = !s.TownLost; // the warning takes the bar's place, as it takes the number's
        }

        var band = ChaosBand(s.Chaos, sim.Config.Chaos.Thresholds);
        if (band != _chaosBand)
        {
            _chaosBand = band;
            _chaosBar.AddThemeStyleboxOverride("fill", _chaosBands[band]); // the theme's own box, swapped, never made
        }

        var clock = sim.Clock;
        var seasonName = sim.Config.Presentation.SeasonNames[clock.SeasonIndex(s.Tick)];
        SetText(_year, Number(clock.YearNumber(s.Tick)));
        SetText(_clock, $"· {seasonName} · {TimeOfDay(clock.HourOfDay(s.Tick))}");
        if (speed != _speedShown)
        {
            _speedShown = speed;
            foreach (var (value, button) in _speedButtons)
            {
                button.ThemeTypeVariation = value == speed ? UiTheme.SelectedButton : string.Empty;
            }
        }

        // Pause is for looking, not answering: every power and law waits for time to move (only THE RESET does not).
        var lost = s.TownLost;
        var held = lost || speed <= 0;
        foreach (var (law, button) in _lawButtons)
        {
            if (button.ButtonPressed != s.IsLawActive(law))
            {
                button.SetPressedNoSignal(s.IsLawActive(law));
            }

            SetDisabled(button, held || s.RunEnded);
        }

        ShowLawLines(sim);

        var dp = sim.Config.DivinePower;
        var one = Input.IsKeyPressed(KeyBindings.One);
        if (one != _oneShown)
        {
            _oneShown = one;
            _bless.Text = BlessLabel(one);
            _inspire.Text = InspireLabel(one);
        }

        SetDisabled(_bless, s.DivinePower < (one ? dp.BlessOneCost : dp.BlessCost) || (one && selected is null) || s.RunEnded || held);
        SetDisabled(_inspire, s.DivinePower < (one ? dp.InspireOneCost : dp.InspireCost) || (one && selected is null) || s.RunEnded || held);
        SetDisabled(_smite, s.DivinePower < dp.SmiteCost || selected is null || s.RunEnded || held);
        ShowHeld(lost ? Held.Lost : speed <= 0 ? Held.Paused : Held.No);
        SetDisabled(_reset, s.RunEnded);
        if (_resetArmedUntil > 0 && Time.GetTicksMsec() / 1000.0 > _resetArmedUntil)
        {
            _resetArmedUntil = 0;
            _reset.Text = "THE RESET";
        }

        SetText(_inspector, selected is null ? "Click a villager to inspect them."
            : CrowdPosition is { } here ? $"{here.K} of {here.N} here (click again for the next)\n{Describe(sim, selected)}"
            : Describe(sim, selected));

        if (_legend.Expanded != _legendExpandedLast)
        {
            // Keep the board clear of the legend below it.
            _legendExpandedLast = _legend.Expanded;
            Board.SetBottomInset(DemandRail.Height + _legend.CustomMinimumSize.Y + 20);
        }

        Board.Refresh(sim, selected?.Id);
        Rail.Refresh(sim, speed);
    }

    /// <summary>
    /// Once the town is lost, or while time stands still, every power and law says why it does not work now; only THE
    /// RESET keeps its tooltip. Runs only when the state flips (back to the normal tooltips when time moves again).
    /// </summary>
    private void ShowHeld(Held held)
    {
        if (held == _showingHeld)
        {
            return;
        }

        _showingHeld = held;
        if (_heardTooltips.Count == 0)
        {
            foreach (var control in _lawButtons.Values.Cast<Control>().Append(_bless).Append(_smite).Append(_inspire))
            {
                _heardTooltips[control] = control.TooltipText;
            }
        }

        foreach (var (control, tooltip) in _heardTooltips)
        {
            control.TooltipText = held switch
            {
                Held.Lost => $"{NoLongerHeard} The town is lost – only THE RESET remains.",
                Held.Paused => $"{Simulation.TimeStandsStill} (THE RESET still works.)",
                _ => tooltip,
            };
        }

        RefreshOpenTooltip();
    }

    /// <summary>
    /// B08: Godot reads a tooltip's text once, when it opens, and only looks again when the cursor moves. A tooltip left
    /// open across a pause flip would keep saying the old thing, so the cursor's position is sent again (it does not move).
    /// </summary>
    private void RefreshOpenTooltip()
    {
        var viewport = GetViewport();
        var at = viewport.GetMousePosition();
        viewport.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at });
    }

    private static string TimeOfDay(int hour) => hour switch
    {
        >= 5 and < 8 => "Dawn",
        >= 8 and < 17 => "Day",
        >= 17 and < 21 => "Dusk",
        _ => "Night",
    };

    private static void SetText(Label label, string text)
    {
        if (label.Text != text)
        {
            label.Text = text;
        }
    }

    private static void SetValue(Godot.Range bar, double value)
    {
        if (Math.Abs(bar.Value - value) > 0.001)
        {
            bar.Value = value;
        }
    }

    private static void SetDisabled(BaseButton button, bool disabled)
    {
        if (button.Disabled != disabled)
        {
            button.Disabled = disabled;
        }
    }

    /// <summary>What the chaos value says once the town is lost (KenPixel has capitals only).</summary>
    public const string LostText = "TOWN LOST";

    /// <summary>Space between the top bar's facts.</summary>
    private const int GroupGap = 8;

    /// <summary>
    /// Puts the widest texts the top bar can ever show into it (a lost town, four- and five-digit counts, a good
    /// harvest, the longest season and time of day) and returns the width the bar then needs. The next
    /// <see cref="Refresh"/> puts the real values back. Lets a test prove the bar fits its longest texts.
    /// </summary>
    public float WidestTopBar(IEnumerable<string> seasonNames)
    {
        var font = UiTheme.ProseFont;
        string Widest(IEnumerable<string> texts) => texts.MaxBy(t => font.GetStringSize(t, HorizontalAlignment.Left, -1, Ui.ProseSize).X)!;
        _population.Text = "8888";
        _plots.Text = "· 88 plots left";
        _food.Text = "88888";
        _foodNote.Text = "· 88.8 a head (good harvest)";
        _power.Text = "888";
        _chaosLabel.Text = LostText;
        _chaosBar.Visible = false;
        _year.Text = "888";
        _clock.Text = $"· {Widest(seasonNames)} · {Widest(new[] { 0, 6, 12, 18 }.Select(TimeOfDay))}";
        _chaosLostShown = !_chaosLostShown; // the next Refresh sets colour and bar again
        return TopBar.GetCombinedMinimumSize().X;
    }

    /// <summary>
    /// Stats · clock · speed buttons, each fact as a prose word and a KenPixel number (D94). No clipping box: the bar is
    /// laid out to fit its longest texts at 1280 px (the smoke test sets them and measures), so nothing is cut off and
    /// nothing runs into the next item. The game's title and REC sit at the head of the side panel instead.
    /// </summary>
    private Control BuildTopBar()
    {
        var bar = Ui.Panel(UiTheme.TopBar);
        bar.AnchorRight = 1;
        bar.OffsetBottom = TopBarHeight;
        bar.MouseFilter = Control.MouseFilterEnum.Pass;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", GroupGap);
        bar.AddChild(row);

        (_population, _plots) = Stat(row, "Population", note: true);
        (_food, _foodNote) = Stat(row, "Food", note: true);
        (_power, _) = Stat(row, "Divine Power", note: false);
        _powerBar = Ui.Bar(UiTheme.PowerBar);
        _powerBar.CustomMinimumSize = new Vector2(56, 14);
        _powerBar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        ((Container)_power.GetParent()).AddChild(_powerBar);

        (_chaosLabel, _) = Stat(row, "Chaos", note: false);
        _chaosBar = Ui.Bar(UiTheme.ChaosBar);
        _chaosBar.CustomMinimumSize = new Vector2(80, 14);
        _chaosBar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        ((Container)_chaosLabel.GetParent()).AddChild(_chaosBar);
        for (var i = 0; i < _chaosBands.Length; i++)
        {
            _chaosBands[i] = UiTheme.Box($"band{i}", UiTheme.ChaosBar);
        }

        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        (_year, _clock) = Stat(row, "Year", note: true);

        // Short labels; the full name and key are in the tooltip.
        var presentation = Config.Presentation;
        var speedRow = new HBoxContainer();
        speedRow.AddThemeConstantOverride("separation", 2);
        row.AddChild(speedRow);
        AddSpeedButton(speedRow, "⏸", 0.0, $"Pause / resume ({KeyBindings.Name(KeyBindings.Pause)})");
        for (var i = 0; i < presentation.Speeds.Count; i++)
        {
            AddSpeedButton(speedRow, SpeedLabel(presentation.Speeds[i]), presentation.Speeds[i],
                $"{presentation.SpeedNames[i]} – {presentation.Speeds[i]:0.##}× ({KeyBindings.Name(KeyBindings.Speed(i))}). Time slows a little while the cursor is on a villager.");
        }

        return bar;
    }

    /// <summary>One top-bar fact: a prose word, a KenPixel value and, if asked, a prose note after it.</summary>
    private static (Label Value, Label Note) Stat(Container row, string word, bool note)
    {
        var group = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        group.AddThemeConstantOverride("separation", 4);
        row.AddChild(group);
        var label = Ui.Label(word, Ui.ProseSize, Palette.TextDim);
        label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        group.AddChild(label);
        var value = Ui.Pixel();
        value.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        group.AddChild(value);
        Label after = null!;
        if (note)
        {
            after = Ui.Label();
            after.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            group.AddChild(after);
        }

        return (value, after);
    }

    /// <summary>A whole number for KenPixel (invariant culture, no separators).</summary>
    private static string Number(double value) => Math.Round(value).ToString("0", System.Globalization.CultureInfo.InvariantCulture);

    private void AddSpeedButton(Container parent, string label, double value, string tip)
    {
        var b = Ui.Button(label, () => SpeedChosen?.Invoke(value), tip);
        b.CustomMinimumSize = new Vector2(32, 0);
        b.AddThemeConstantOverride("h_separation", 0);
        _speedButtons[value] = b;
        parent.AddChild(b);
    }

    /// <summary>"¾×", "1×", "1½×", "2×" – a speed multiplier as a short button label.</summary>
    public static string SpeedLabel(double speed)
    {
        var whole = Math.Floor(speed);
        var fraction = speed - whole;
        var glyph = Math.Abs(fraction - 0.25) < 1e-9 ? "¼" : Math.Abs(fraction - 0.5) < 1e-9 ? "½" : Math.Abs(fraction - 0.75) < 1e-9 ? "¾" : null;
        if (fraction < 1e-9)
        {
            return $"{whole:0}×";
        }

        return glyph is null ? $"{speed:0.##}×" : whole == 0 ? $"{glyph}×" : $"{whole:0}{glyph}×";
    }

    private Control BuildSidePanel()
    {
        var panel = Ui.Panel();
        panel.AnchorLeft = 1;
        panel.AnchorRight = 1;
        panel.AnchorBottom = 1;
        panel.OffsetLeft = -SidePanelWidth;
        panel.OffsetTop = TopBarHeight + 4;
        panel.ClipContents = true;
        var scroll = _sideScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        panel.AddChild(scroll);
        var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        col.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(col);

        TitleRow = BuildTitleRow();
        col.AddChild(TitleRow);
        col.AddChild(Ui.Heading("Laws", "decrees are free"));
        foreach (var definition in Config.Laws.Definitions)
        {
            var law = definition.Id;
            var check = new CheckButton { Text = definition.Name, TooltipText = LawTooltip.For(Config, law), FocusMode = Control.FocusModeEnum.None };
            check.Toggled += on => LawToggled?.Invoke(law, on);
            _lawButtons[law] = check;
            var line = Ui.Label(colour: Palette.TextDim);
            line.Visible = false;
            _lawLines[law] = line;
            var row = new VBoxContainer();
            row.AddThemeConstantOverride("separation", 0);
            row.AddChild(check);
            row.AddChild(line);
            col.AddChild(row);
        }

        col.AddChild(new HSeparator());
        col.AddChild(Ui.Heading("Divine powers", $"keys {KeyBindings.Name(KeyBindings.Bless)} · {KeyBindings.Name(KeyBindings.Smite)} · {KeyBindings.Name(KeyBindings.Inspire)}"));
        var dp = Config.DivinePower;
        _bless = Ui.Button(BlessLabel(one: false), () => BlessRequested?.Invoke(Input.IsKeyPressed(KeyBindings.One)),
            $"[{KeyBindings.Name(KeyBindings.Bless)}] Costs {dp.BlessCost:0} power. {dp.BlessFood:0} food + {dp.BlessFoodPerVillager:0.#} per villager for the stockpile, and joy within {Counted.Of(dp.BlessRadius, "tile", "tiles")} of the selected villager (or the plaza).\n" +
            $"With {KeyBindings.Name(KeyBindings.One)} ({dp.BlessOneCost:0} power): only the selected villager. Joy for their house and an end to their mourning, no food.");
        _smite = Ui.Button($"Smite {dp.SmiteCost:0}", () => SmiteRequested?.Invoke(), $"[{KeyBindings.Name(KeyBindings.Smite)}] Costs {dp.SmiteCost:0} power. Kill the selected villager. The others will obey… for now.");
        _inspire = Ui.Button(InspireLabel(one: false), () => InspireRequested?.Invoke(Input.IsKeyPressed(KeyBindings.One)),
            $"[{KeyBindings.Name(KeyBindings.Inspire)}] Costs {dp.InspireCost:0} power. Raise obedience within {Counted.Of(dp.InspireRadius, "tile", "tiles")} of the selected villager (or the plaza) for {Counted.Of(dp.InspireDurationHours / Config.Time.HoursPerDay, "day", "days", "0.#")}.\n" +
            $"With {KeyBindings.Name(KeyBindings.One)} ({dp.InspireOneCost:0} power): only the selected villager, and part of the obedience stays.");
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 4);
        foreach (var power in new[] { _bless, _smite, _inspire })
        {
            power.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }

        grid.AddChild(_bless);
        grid.AddChild(_smite);
        grid.AddChild(_inspire);
        col.AddChild(grid);
        _reset = Ui.Button("THE RESET", OnResetPressed, "Wipe out everyone at once. Ends the run. Click twice.");
        _reset.ThemeTypeVariation = UiTheme.DangerButton;
        col.AddChild(_reset);

        col.AddChild(new HSeparator());
        col.AddChild(Ui.Heading("Inspector"));
        _inspector = Ui.Label();
        _inspector.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _inspector.CustomMinimumSize = new Vector2(270, 0);
        col.AddChild(_inspector);

        col.AddChild(new HSeparator());
        col.AddChild(Ui.Heading("What happened"));
        Feed = new EventFeed();
        col.AddChild(Feed);
        return panel;
    }

    /// <summary>The game's name in KenPixel, the REC mark of the playtest log (D88) and, small and dim below, which build this is.</summary>
    private Control BuildTitleRow()
    {
        var head = new VBoxContainer();
        head.AddThemeConstantOverride("separation", 0);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(Ui.Pixel(CoreInfo.GameName, Palette.Ambiguous));
        _rec = Ui.Label("● REC", Ui.ProseSize, Palette.Warning);
        _rec.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _rec.MouseFilter = Control.MouseFilterEnum.Stop;
        _rec.TooltipText = "Playtest log: what you do with the cards is written to a local file (user://playtests). Nothing leaves this machine. " +
                           "On only because the game was started with --playtest-log. See docs/playtest-1a.md.";
        _rec.Visible = false;
        row.AddChild(_rec);
        head.AddChild(row);
        VersionLabel = Ui.Label("v" + PlaytestTap.Build.Replace("+", " · "), VersionSize, Palette.TextDim);
        head.AddChild(VersionLabel);
        return head;
    }

    private void OnResetPressed()
    {
        var now = Time.GetTicksMsec() / 1000.0;
        if (_resetArmedUntil > now)
        {
            _resetArmedUntil = 0;
            _reset.Text = "THE RESET";
            ResetRequested?.Invoke();
            return;
        }

        _resetArmedUntil = now + 3;
        _reset.Text = "Click again to wipe them all";
    }

    private string BlessLabel(bool one) => one ? $"Bless one {Config.DivinePower.BlessOneCost:0}" : $"Bless {Config.DivinePower.BlessCost:0}";

    private string InspireLabel(bool one) => one ? $"Inspire one {Config.DivinePower.InspireOneCost:0}" : $"Inspire {Config.DivinePower.InspireCost:0}";

    private static string Describe(Simulation sim, Villager v)
    {
        var partner = sim.Context.FindVillager(v.PartnerId);
        var n = v.Needs;
        var t = v.Traits;
        var ctx = sim.Context;
        var broken = v.LawsBroken == 0 ? "never"
            : $"{v.LawsBroken}× (last: {(v.LastLawBroken is { } l ? sim.Config.Laws.Get(l).Name : "?")}) · {DemandFacts.BreaksThisYear(ctx, v)} this year";
        var home = DemandFacts.Home(ctx, v) is { } h ? $"{h.Residents} in a house for {h.Capacity}" : "homeless";

        // The demand cards' deciding facts (design-v0.2 §2.5): they live here, one click from the card, never on it.
        var lastBreak = DemandFacts.LastBreakMadeHungry(ctx, v) switch
        {
            true => "\nLast break: made hungry",
            false => "\nLast break: not hungry",
            _ => string.Empty,
        };
        var prayed = DemandFacts.PrayedHungry(ctx, v) is { } hunger ? $"\nPrayed hungry ({hunger:0})" : string.Empty;

        // While a card about them is open, what decides it stands right under the name, before who accuses them: with every
        // law on, only the inspector's first lines are above the fold (the law lines, F1). Otherwise the law breaks follow the
        // needs, so they can be read before a smite (D139).
        // An open trial shows its own facts, as they stood when it opened: they decide, not what happens since (B01, D129).
        var trial = DemandFacts.OpenAbout<Trial>(ctx, v);
        var laws = trial is null ? $"\nLaws broken: {broken}{lastBreak}" : $"\n{CaseFacts(sim, trial)}";
        var household = $"\nHome: {home}{prayed}";
        var needs = $"\nHunger {n.Hunger:0}  Energy {n.Energy:0}  Happiness {n.Happiness:0}";
        var petition = DemandFacts.OpenAbout<Petition>(ctx, v);
        var repeal = petition?.Kind == PetitionKind.Repeal;
        var judged = trial is not null || DemandFacts.OpenAbout<Confession>(ctx, v) is not null
            || DemandFacts.OpenAbout<Ringleader>(ctx, v) is not null || repeal;
        var praying = petition is not null && !repeal;
        return $"{v.FullName}{(judged ? laws : string.Empty)}{(repeal ? needs : string.Empty)}{(praying ? household : string.Empty)}{DescribeCase(sim, v)}\n" +
               $"{v.Sex}, {Counted.Of(Math.Floor(sim.Context.YearsOld(v)), "year", "years")} ({v.Stage}{(v.Id == sim.State.ProphetId ? ", the prophet" : Roles.IsRingleader(ctx, v) ? ", a ringleader" : string.Empty)}) – {v.Activity}{(repeal ? string.Empty : needs)}{(judged ? string.Empty : laws)}\n" +
               $"Obedience {t.Obedience:0.00}  Faith {t.Faith:0.00}\nFertility {t.Fertility:0.00}  Greed {t.Greed:0.00}\n" +
               $"Partner: {partner?.FullName ?? "none"}\n" +
               $"Children: {v.ChildrenCount} ({v.ChildrenWithPartner} with partner)" +
               $"{(praying ? string.Empty : household)}\n" +
               DescribeTies(sim, v);
    }

    /// <summary>What a trial is judged on, e.g. "When accused: 3 breaks this year (last: No Stealing), made hungry".</summary>
    private static string CaseFacts(Simulation sim, Trial trial)
    {
        var last = trial.LastLaw is { } law ? $" (last: {sim.Config.Laws.Get(law).Name}){(trial.MadeHungry == true ? ", made hungry" : ", not hungry")}" : string.Empty;
        return $"When accused: {Counted.Of(trial.BreaksAtRaise, "break", "breaks")} this year{last}";
    }

    /// <summary>
    /// The facts behind a card about this villager: who accuses them and why that one is angry, whom a ringleader has
    /// stirred, which law stood when the prophet spoke, or – for anyone of the two families – the feud's grudges, the
    /// oldest first.
    /// </summary>
    private static string DescribeCase(Simulation sim, Villager v)
    {
        string Year(long tick) => $"year {sim.Clock.YearNumber(tick)}";
        var text = string.Empty;
        if (DemandFacts.OpenAbout<Trial>(sim.Context, v) is { Grudge: { } grudge })
        {
            text += $"\nAccuser: {grudge.HolderName} (grudge: {CauseText(grudge.Cause)}, {Year(grudge.SinceTick)})";
        }

        if (DemandFacts.OpenAbout<Ringleader>(sim.Context, v) is not null)
        {
            var (stirred, friends) = DemandFacts.Stirred(sim.Context, v);
            var obedience = Roles.Friends(sim.Context, v).Select(f => f.Traits.Obedience).DefaultIfEmpty().Average();
            text += $"\nStirred up: {stirred} of {Counted.Of(friends, "friend", "friends")} (their obedience: {obedience:0.00})";
        }

        if (DemandFacts.OpenAbout<Prophecy>(sim.Context, v) is { } claim)
        {
            text += $"\nWhen they spoke, {sim.Config.Laws.Get(claim.Law).Name} was {(claim.LawWasOn ? "law" : "not law")}";
        }

        if (DemandFacts.FeudOf(sim.Context, v) is { } feud)
        {
            text += $"\nFeud: {feud.AName} and {feud.BName}" + string.Concat(feud.Grudges.Take(FeudLines).Select((g, i) =>
                $"\n{(i == 0 ? "First, " : string.Empty)}{Year(g.SinceTick)}: {g.HolderName} ({(g.HolderInA ? feud.AName : feud.BName)}) against {g.TargetName} ({CauseText(g.Cause)})"));
        }

        return text;
    }

    /// <summary>The "Ties" section: who is mourned, resented or feared for, grudges with their cause and year, who raised and who influences them, friends (rarest first: it may need scrolling).</summary>
    private static string DescribeTies(Simulation sim, Villager v)
    {
        string Name(Tie t) => sim.Context.FindVillager(t.OtherId)?.FullName ?? "someone";
        var friends = v.Ties.Where(t => t.Kind == TieKind.Friend).Select(Name).ToList();
        var grudges = v.Ties.Where(t => t.Kind == TieKind.Grudge)
            .Select(t => $"Grudge: {Name(t)} ({CauseText(t.Cause)}, year {sim.Clock.YearNumber(t.SinceTick)})\n");
        var mourned = v.Griefs.Select(g => $"Mourning: {g.DeadName} ({g.Bond.ToString().ToLowerInvariant()})\n");
        var raised = v.RaisedBy.Count == 0 ? string.Empty : $"Raised by {RaisedBy(v.RaisedBy)}\n";
        var words = Roles.Friends(sim.Context, v).Select(f => (f.FullName, Word: Roles.Word(sim.Context, f))).Where(f => f.Word is not null)
            .Select(f => $"{f.FullName} ({f.Word})").ToList();
        var influenced = words.Count == 0 ? string.Empty : $"Influenced by: {string.Join(", ", words)}\n";
        var feelings = v.Feelings.Select(f => $"{f.Kind}: {f.AboutName}\n");
        return $"— Ties —\n{string.Concat(mourned)}{string.Concat(feelings)}{string.Concat(grudges)}{raised}{influenced}Friends: {(friends.Count == 0 ? "none" : string.Join(", ", friends))}";
    }

    private static string RaisedBy(IReadOnlyList<Upbringer> parents) => parents.Count > 1 && parents.All(p => p.BrokeLaws)
        ? $"{string.Join(" & ", parents.Select(p => p.Name))} (both law-breakers)"
        : string.Join(" & ", parents.Select(p => p.Name + (p.BrokeLaws ? " (law-breaker)" : string.Empty)));

    /// <summary>The feud's oldest grudges the inspector lists: the first decides, the rest show it goes both ways.</summary>
    private const int FeudLines = 3;

    private static string CauseText(TieCause cause) => cause switch
    {
        TieCause.WitnessedTheft => "saw them steal",
        TieCause.HeardOfTheft => "heard they steal",
        TieCause.Fight => "a fight",
        TieCause.Accusation => "an accusation",
        _ => cause.ToString().ToLowerInvariant(),
    };

    /// <summary>How many of the configured chaos thresholds have been passed (0–3): picks the bar's fill.</summary>
    private static int ChaosBand(double chaos, IReadOnlyList<double> thresholds)
    {
        var band = 0;
        foreach (var t in thresholds)
        {
            if (chaos >= t)
            {
                band++;
            }
        }

        return Math.Min(band, 3);
    }

    /// <summary>Why the powers and laws are held back right now, if they are.</summary>
    private enum Held
    {
        No,
        Paused,
        Lost,
    }
}
