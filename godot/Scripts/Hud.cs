using Godot;
using Spg.Core;
using Spg.Core.Config;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Runs;

namespace StopPlayingGod;

/// <summary>
/// The in-play HUD: town stats, chaos meter, clock + speed, laws, powers, villager inspector and event feed.
/// It only *shows* state and raises intents; <see cref="Main"/> turns intents into Core commands.
/// Never shows the Verdict score (pillar 2).
/// </summary>
public sealed partial class Hud : CanvasLayer
{
    private readonly Dictionary<LawId, CheckButton> _lawButtons = new();
    private readonly Dictionary<double, Button> _speedButtons = new();
    private Legend _legend = null!;
    private bool _legendExpandedLast = true;
    private Label _population = null!;
    private Label _food = null!;
    private Label _power = null!;
    private ProgressBar _powerBar = null!;
    private Label _chaosLabel = null!;
    private ProgressBar _chaosBar = null!;
    private StyleBoxFlat _chaosFill = null!;
    private Label _clock = null!;
    private Label _inspector = null!;
    private Button _bless = null!;
    private Button _smite = null!;
    private Button _inspire = null!;
    private Button _reset = null!;
    private double _resetArmedUntil;
    private readonly Dictionary<Control, string> _heardTooltips = new();
    private bool _showingLost;

    /// <summary>What the god is told when a lost town ignores them (Core rejects the command with the same words).</summary>
    public const string NoLongerHeard = Simulation.NoLongerHeard;

    public event Action<double>? SpeedChosen;

    public event Action<LawId, bool>? LawToggled;

    public event Action? BlessRequested;

    public event Action? SmiteRequested;

    public event Action? InspireRequested;

    public event Action? ResetRequested;

    /// <summary>The god pressed Grant on a prayer card (the prayer's id).</summary>
    public event Action<int>? PetitionGrantRequested;

    /// <summary>A villager was picked on the board or on a prayer card (select them like a click on the map).</summary>
    public event Action<int>? VillagerChosen;

    public bool LegendExpanded => _legend.Expanded;

    /// <summary>Screen rectangle of the legend (the smoke test checks the board stays clear of it).</summary>
    public Rect2 LegendRect => _legend.GetGlobalRect();

    /// <summary>What the inspector shows right now (the smoke test reads it).</summary>
    public string InspectorText => _inspector.Text;

    /// <summary>The villager board (collapsed to a tab until opened).</summary>
    public VillagerBoardPanel Board { get; private set; } = null!;

    /// <summary>The open prayers, top right of the map.</summary>
    public PetitionPanel Prayers { get; private set; } = null!;

    public EventFeed Feed { get; private set; } = null!;

    /// <summary>The top bar; the smoke test checks that its minimum width fits a 1280-wide viewport.</summary>
    public Control TopBar { get; private set; } = null!;

    /// <summary>Balance data the HUD describes (costs, durations, thresholds). Set before the HUD enters the tree.</summary>
    public GameConfig Config { get; set; } = null!;

    public const float SidePanelWidth = 300;
    public const float TopBarHeight = 44;

    public override void _Ready()
    {
        Layer = 10;
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        TopBar = BuildTopBar();
        root.AddChild(TopBar);
        root.AddChild(BuildSidePanel());

        _legend = new Legend(UiSettings.LegendStartsExpanded()) { Name = "Legend" };
        root.AddChild(_legend);
        _legendExpandedLast = !_legend.Expanded;

        Board = new VillagerBoardPanel(Config.Presentation, Config.Laws) { Name = "VillagerBoard" };
        Board.VillagerChosen += id => VillagerChosen?.Invoke(id);
        root.AddChild(Board);

        Prayers = new PetitionPanel(Config.Petitions.MaxOpenAtOnce) { Name = "Prayers" };
        Prayers.AnchorLeft = 1;
        Prayers.AnchorRight = 1;
        Prayers.OffsetLeft = -SidePanelWidth - PetitionPanel.CardWidth - 10;
        Prayers.OffsetRight = -SidePanelWidth - 10;
        Prayers.OffsetTop = TopBarHeight + 10;
        Prayers.GrantRequested += id => PetitionGrantRequested?.Invoke(id);
        Prayers.PetitionerChosen += id => VillagerChosen?.Invoke(id);
        root.AddChild(Prayers);
    }

    public void ToggleBoard() => Board.Expanded = !Board.Expanded;

    public void ToggleLegend() => _legend.Expanded = !_legend.Expanded;

    /// <summary>
    /// True if <paramref name="screenPoint"/> is over a HUD overlay that keeps the mouse from the map: the legend, the
    /// villager board, or a button of a prayer card (the rest of a card lets the map through).
    /// </summary>
    public bool IsOverOverlay(Vector2 screenPoint) =>
        _legend.GetGlobalRect().HasPoint(screenPoint) || Board.GetGlobalRect().HasPoint(screenPoint) || Prayers.TakesMouseAt(screenPoint);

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
        SetText(_population, $"Population {s.Population}");
        SetText(_food, $"Food {s.Food:0}{harvest}");
        SetText(_power, $"Divine Power {s.DivinePower:0}");
        SetValue(_powerBar, Math.Round(s.DivinePower));
        SetValue(_chaosBar, Math.Round(s.Chaos));
        SetText(_chaosLabel, s.TownLost ? "CHAOS – TOWN LOST" : $"Chaos {s.Chaos:0}");
        var chaosColour = ChaosColour(s.Chaos, sim.Config.Chaos.Thresholds);
        if (_chaosFill.BgColor != chaosColour)
        {
            _chaosFill.BgColor = chaosColour;
        }

        var clock = sim.Clock;
        var seasonName = sim.Config.Presentation.SeasonNames[clock.SeasonIndex(s.Tick)];
        SetText(_clock, $"Year {clock.YearAt(s.Tick) + 1} · {seasonName} · {TimeOfDay(clock.HourOfDay(s.Tick))}");
        foreach (var (value, button) in _speedButtons)
        {
            var modulate = value == speed ? Palette.Good : Colors.White;
            if (button.Modulate != modulate)
            {
                button.Modulate = modulate;
            }
        }

        var lost = s.TownLost;
        foreach (var (law, button) in _lawButtons)
        {
            if (button.ButtonPressed != s.IsLawActive(law))
            {
                button.SetPressedNoSignal(s.IsLawActive(law));
            }

            SetDisabled(button, lost || s.RunEnded);
        }

        var dp = sim.Config.DivinePower;
        SetDisabled(_bless, s.DivinePower < dp.BlessCost || s.RunEnded || lost);
        SetDisabled(_inspire, s.DivinePower < dp.InspireCost || s.RunEnded || lost);
        SetDisabled(_smite, s.DivinePower < dp.SmiteCost || selected is null || s.RunEnded || lost);
        ShowLost(lost);
        SetDisabled(_reset, s.RunEnded);
        if (_resetArmedUntil > 0 && Time.GetTicksMsec() / 1000.0 > _resetArmedUntil)
        {
            _resetArmedUntil = 0;
            _reset.Text = "THE RESET";
        }

        SetText(_inspector, selected is null ? "Click a villager to inspect them." : Describe(sim, selected));

        if (_legend.Expanded != _legendExpandedLast)
        {
            // Keep the board clear of the legend below it.
            _legendExpandedLast = _legend.Expanded;
            Board.SetBottomInset(_legend.CustomMinimumSize.Y + 20);
        }

        Board.Refresh(sim, selected?.Id);
        Prayers.Refresh(sim);
    }

    /// <summary>
    /// Once the town is lost, every power and law says why it no longer works; only THE RESET keeps its tooltip.
    /// Runs only when the state flips (new world: back to the normal tooltips).
    /// </summary>
    private void ShowLost(bool lost)
    {
        if (lost == _showingLost)
        {
            return;
        }

        _showingLost = lost;
        if (_heardTooltips.Count == 0)
        {
            foreach (var control in _lawButtons.Values.Cast<Control>().Append(_bless).Append(_smite).Append(_inspire))
            {
                _heardTooltips[control] = control.TooltipText;
            }
        }

        foreach (var (control, tooltip) in _heardTooltips)
        {
            control.TooltipText = lost ? $"{NoLongerHeard} The town is lost – only THE RESET remains." : tooltip;
        }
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

    /// <summary>
    /// Title · stats · clock · speed buttons. The stats sit in a clipping box with no minimum width, so on a narrow
    /// window they are cut off instead of pushing the bar (and the speed buttons) past the right edge.
    /// </summary>
    private Control BuildTopBar()
    {
        var bar = Ui.Panel(margin: 6);
        bar.AnchorRight = 1;
        bar.OffsetBottom = TopBarHeight;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        bar.AddChild(row);

        row.AddChild(Ui.Label(CoreInfo.GameName, 16, Palette.Ambiguous));

        // A plain Control (not a container) reports no minimum size of its own: the stats can only shrink.
        var statsClip = new Control { ClipContents = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Pass };
        row.AddChild(statsClip);
        var stats = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        stats.AddThemeConstantOverride("separation", 10);
        stats.SetAnchorsPreset(Control.LayoutPreset.LeftWide);
        statsClip.AddChild(stats);

        _population = Ui.Label();
        _food = Ui.Label();
        stats.AddChild(_population);
        stats.AddChild(_food);

        var powerBox = new HBoxContainer();
        _power = Ui.Label();
        _powerBar = Ui.Bar(new Color(0.6f, 0.75f, 1f));
        _powerBar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        powerBox.AddChild(_power);
        powerBox.AddChild(_powerBar);
        stats.AddChild(powerBox);

        var chaosBox = new HBoxContainer();
        _chaosLabel = Ui.Label();
        (_chaosBar, _chaosFill) = Ui.BarWithFill(Palette.Good);
        _chaosBar.CustomMinimumSize = new Vector2(110, 14);
        _chaosBar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        chaosBox.AddChild(_chaosLabel);
        chaosBox.AddChild(_chaosBar);
        stats.AddChild(chaosBox);

        _clock = Ui.Label();
        row.AddChild(_clock);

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

    private void AddSpeedButton(Container parent, string label, double value, string tip)
    {
        var b = Ui.Button(label, () => SpeedChosen?.Invoke(value), tip);
        b.CustomMinimumSize = new Vector2(34, 0);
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
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        panel.AddChild(scroll);
        var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        col.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(col);

        col.AddChild(Ui.Heading("Laws – decrees are free"));
        foreach (var definition in Config.Laws.Definitions)
        {
            var law = definition.Id;
            var check = new CheckButton { Text = definition.Name, TooltipText = LawTooltip.For(Config, law), FocusMode = Control.FocusModeEnum.None };
            check.Toggled += on => LawToggled?.Invoke(law, on);
            _lawButtons[law] = check;
            col.AddChild(check);
        }

        col.AddChild(new HSeparator());
        col.AddChild(Ui.Heading($"Divine powers (keys {KeyBindings.Name(KeyBindings.Bless)} · {KeyBindings.Name(KeyBindings.Smite)} · {KeyBindings.Name(KeyBindings.Inspire)})"));
        var dp = Config.DivinePower;
        _bless = Ui.Button($"Bless {dp.BlessCost:0}", () => BlessRequested?.Invoke(),
            $"[{KeyBindings.Name(KeyBindings.Bless)}] Costs {dp.BlessCost:0} power. {dp.BlessFood:0} food + {dp.BlessFoodPerVillager:0.#} per villager for the stockpile, and joy within {dp.BlessRadius} tiles of the selected villager (or the plaza).");
        _smite = Ui.Button($"Smite {dp.SmiteCost:0}", () => SmiteRequested?.Invoke(), $"[{KeyBindings.Name(KeyBindings.Smite)}] Costs {dp.SmiteCost:0} power. Kill the selected villager. The others will obey… for now.");
        _inspire = Ui.Button($"Inspire {dp.InspireCost:0}", () => InspireRequested?.Invoke(),
            $"[{KeyBindings.Name(KeyBindings.Inspire)}] Costs {dp.InspireCost:0} power. Raise obedience within {dp.InspireRadius} tiles of the selected villager (or the plaza) for {dp.InspireDurationHours / Config.Time.HoursPerDay:0.#} days.");
        var grid = new GridContainer { Columns = 3 };
        grid.AddChild(_bless);
        grid.AddChild(_smite);
        grid.AddChild(_inspire);
        col.AddChild(grid);
        _reset = Ui.Button("THE RESET", OnResetPressed, "Wipe out everyone at once. Ends the run. Click twice.");
        _reset.Modulate = Palette.Warning;
        col.AddChild(_reset);

        col.AddChild(new HSeparator());
        col.AddChild(Ui.Heading("Inspector"));
        _inspector = Ui.Label(size: 12);
        _inspector.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _inspector.CustomMinimumSize = new Vector2(270, 0);
        col.AddChild(_inspector);

        col.AddChild(new HSeparator());
        col.AddChild(Ui.Heading("What happened"));
        Feed = new EventFeed();
        col.AddChild(Feed);
        return panel;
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

    private static string Describe(Simulation sim, Villager v)
    {
        var partner = sim.Context.FindVillager(v.PartnerId);
        var n = v.Needs;
        var t = v.Traits;
        var broken = v.LawsBroken == 0 ? "never" : $"{v.LawsBroken}× (last: {(v.LastLawBroken is { } l ? sim.Config.Laws.Get(l).Name : "?")})";
        return $"{v.FullName}\n" +
               $"{v.Sex}, {Math.Floor(sim.Context.YearsOld(v)):0} years ({v.Stage}) – {v.Activity}\n" +
               $"Hunger {n.Hunger:0}  Energy {n.Energy:0}  Happiness {n.Happiness:0}\n" +
               $"Obedience {t.Obedience:0.00}  Faith {t.Faith:0.00}\nFertility {t.Fertility:0.00}  Greed {t.Greed:0.00}\n" +
               $"Partner: {partner?.FullName ?? "none"}\n" +
               $"Children: {v.ChildrenCount} ({v.ChildrenWithPartner} with partner)\n" +
               $"Home: {(v.HomeId is { } h ? $"house #{h}" : "homeless")}\nLaws broken: {broken}";
    }

    private static readonly Color[] ChaosBands = [Palette.Good, Palette.Ambiguous, new Color(1f, 0.6f, 0.25f), Palette.Warning];

    /// <summary>Colour by how many of the configured chaos thresholds have been passed.</summary>
    private static Color ChaosColour(double chaos, IReadOnlyList<double> thresholds)
    {
        var band = 0;
        foreach (var t in thresholds)
        {
            if (chaos >= t)
            {
                band++;
            }
        }

        return ChaosBands[Math.Min(band, ChaosBands.Length - 1)];
    }
}
