using Godot;
using Spg.Core;
using Spg.Core.Config;
using Spg.Core.Demands;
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
    private Held _showingHeld;
    private Label _rec = null!;

    /// <summary>What the god is told when a lost town ignores them (Core rejects the command with the same words).</summary>
    public const string NoLongerHeard = Simulation.NoLongerHeard;

    public event Action<double>? SpeedChosen;

    public event Action<LawId, bool>? LawToggled;

    public event Action? BlessRequested;

    public event Action? SmiteRequested;

    public event Action? InspireRequested;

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

    /// <summary>Screen rectangle of the legend (the smoke test checks the board stays clear of it).</summary>
    public Rect2 LegendRect => _legend.GetGlobalRect();

    /// <summary>True when no power or law button can be pressed (paused or lost); THE RESET is not one of them.</summary>
    public bool PowersHeld => _bless.Disabled && _inspire.Disabled && _smite.Disabled && _lawButtons.Values.All(b => b.Disabled);

    /// <summary>"k of n" when the selected villager stands in a capped crowd (Main sets it before <see cref="Refresh"/>).</summary>
    public (int K, int N)? CrowdPosition { get; set; }

    /// <summary>What the inspector shows right now (the smoke test reads it).</summary>
    public string InspectorText => _inspector.Text;

    /// <summary>The villager board (collapsed to a tab until opened).</summary>
    public VillagerBoardPanel Board { get; private set; } = null!;

    /// <summary>The open demands: three fixed slots along the bottom, below the map.</summary>
    public DemandRail Rail { get; private set; } = null!;

    public EventFeed Feed { get; private set; } = null!;

    /// <summary>The top bar; the smoke test checks that its minimum width fits a 1280-wide viewport.</summary>
    public Control TopBar { get; private set; } = null!;

    /// <summary>Balance data the HUD describes (costs, durations, thresholds). Set before the HUD enters the tree.</summary>
    public GameConfig Config { get; set; } = null!;

    /// <summary>The art the legend draws its world items from (the same catalog as the map). Set before the HUD enters the tree.</summary>
    public SpriteCatalog Catalog { get; set; } = null!;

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
        SetText(_population, $"Population {s.Population} · {DemandFacts.FreePlots(sim.Context)} plots left");
        SetText(_food, $"Food {s.Food:0} · {DemandFacts.FoodPerHead(s):0.0} a head{harvest}");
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

        var dp = sim.Config.DivinePower;
        SetDisabled(_bless, s.DivinePower < dp.BlessCost || s.RunEnded || held);
        SetDisabled(_inspire, s.DivinePower < dp.InspireCost || s.RunEnded || held);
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
        _rec = Ui.Label("● REC", 12, Palette.Warning);
        _rec.MouseFilter = Control.MouseFilterEnum.Stop;
        _rec.TooltipText = "Playtest log: what you do with the cards is written to a local file (user://playtests). Nothing leaves this machine. " +
                           "Off: [playtest] log=false in user://ui.cfg, or start with --no-playtest-log. See docs/playtest-1a.md.";
        _rec.Visible = false;
        row.AddChild(_rec);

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
        return $"{v.FullName}\n" +
               $"{v.Sex}, {sim.Context.YearsOld(v):0} years ({v.Stage}) – {v.Activity}\n" +
               $"Hunger {n.Hunger:0}  Energy {n.Energy:0}  Happiness {n.Happiness:0}\n" +
               $"Obedience {t.Obedience:0.00}  Faith {t.Faith:0.00}\nFertility {t.Fertility:0.00}  Greed {t.Greed:0.00}\n" +
               $"Partner: {partner?.FullName ?? "none"}\n" +
               $"Children: {v.ChildrenCount} ({v.ChildrenWithPartner} with partner)\n" +
               $"Home: {home}\nLaws broken: {broken}{lastBreak}{prayed}";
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

    /// <summary>Why the powers and laws are held back right now, if they are.</summary>
    private enum Held
    {
        No,
        Paused,
        Lost,
    }
}
