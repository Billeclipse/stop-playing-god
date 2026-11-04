using Godot;
using Spg.Core;
using Spg.Core.Config;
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

    public event Action<double>? SpeedChosen;

    public event Action<LawId, bool>? LawToggled;

    public event Action? BlessRequested;

    public event Action? SmiteRequested;

    public event Action? InspireRequested;

    public event Action? ResetRequested;

    public EventFeed Feed { get; private set; } = null!;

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
        root.AddChild(BuildTopBar());
        root.AddChild(BuildSidePanel());

        _legend = new Legend(UiSettings.LegendStartsExpanded()) { Name = "Legend" };
        root.AddChild(_legend);
    }

    public void ToggleLegend() => _legend.Expanded = !_legend.Expanded;

    /// <summary>True if <paramref name="screenPoint"/> is over a HUD overlay drawn on top of the map (the legend).</summary>
    public bool IsOverOverlay(Vector2 screenPoint) => _legend.GetGlobalRect().HasPoint(screenPoint);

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

        foreach (var (law, button) in _lawButtons)
        {
            if (button.ButtonPressed != s.IsLawActive(law))
            {
                button.SetPressedNoSignal(s.IsLawActive(law));
            }
        }

        var dp = sim.Config.DivinePower;
        SetDisabled(_bless, s.DivinePower < dp.BlessCost || s.RunEnded);
        SetDisabled(_inspire, s.DivinePower < dp.InspireCost || s.RunEnded);
        SetDisabled(_smite, s.DivinePower < dp.SmiteCost || selected is null || s.RunEnded);
        SetDisabled(_reset, s.RunEnded);
        if (_resetArmedUntil > 0 && Time.GetTicksMsec() / 1000.0 > _resetArmedUntil)
        {
            _resetArmedUntil = 0;
            _reset.Text = "THE RESET";
        }

        SetText(_inspector, selected is null ? "Click a villager to inspect them." : Describe(sim, selected));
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

    private Control BuildTopBar()
    {
        var bar = Ui.Panel(margin: 6);
        bar.AnchorRight = 1;
        bar.OffsetBottom = TopBarHeight;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        bar.AddChild(row);

        row.AddChild(Ui.Label(CoreInfo.GameName, 16, Palette.Ambiguous));
        _population = Ui.Label();
        _food = Ui.Label();
        row.AddChild(_population);
        row.AddChild(_food);

        var powerBox = new HBoxContainer();
        _power = Ui.Label();
        _powerBar = Ui.Bar(new Color(0.6f, 0.75f, 1f));
        powerBox.AddChild(_power);
        powerBox.AddChild(_powerBar);
        row.AddChild(powerBox);

        var chaosBox = new HBoxContainer();
        _chaosLabel = Ui.Label();
        (_chaosBar, _chaosFill) = Ui.BarWithFill(Palette.Good);
        _chaosBar.CustomMinimumSize = new Vector2(110, 14);
        chaosBox.AddChild(_chaosLabel);
        chaosBox.AddChild(_chaosBar);
        row.AddChild(chaosBox);

        var spacer = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(spacer);
        _clock = Ui.Label();
        row.AddChild(_clock);
        var presentation = Config.Presentation;
        var speeds = new List<(string Label, double Value, string Tip)> { ("Pause", 0.0, $"Pause / resume ({KeyBindings.Name(KeyBindings.Pause)})") };
        for (var i = 0; i < presentation.Speeds.Count; i++)
        {
            speeds.Add((presentation.SpeedNames[i], presentation.Speeds[i],
                $"{presentation.SpeedNames[i]} ({KeyBindings.Name(KeyBindings.Speed(i))}). Time slows a little while the cursor is on a villager."));
        }

        foreach (var (label, value, tip) in speeds)
        {
            var b = Ui.Button(label, () => SpeedChosen?.Invoke(value), tip);
            _speedButtons[value] = b;
            row.AddChild(b);
        }

        return bar;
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
        foreach (var law in Enum.GetValues<LawId>())
        {
            var check = new CheckButton { Text = TownActionKinds.LawName(law), TooltipText = LawTooltip(law, Config), FocusMode = Control.FocusModeEnum.None };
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
        var broken = v.LawsBroken == 0 ? "never" : $"{v.LawsBroken}× (last: {(v.LastLawBroken is { } l ? TownActionKinds.LawName(l) : "?")})";
        return $"{v.FullName}\n" +
               $"{v.Sex}, {sim.Context.YearsOld(v):0} years ({v.Stage}) – {v.Activity}\n" +
               $"Hunger {n.Hunger:0}  Energy {n.Energy:0}  Happiness {n.Happiness:0}\n" +
               $"Obedience {t.Obedience:0.00}  Faith {t.Faith:0.00}\nFertility {t.Fertility:0.00}  Greed {t.Greed:0.00}\n" +
               $"Partner: {partner?.FullName ?? "none"}\n" +
               $"Children: {v.ChildrenCount} ({v.ChildrenWithPartner} with partner)\n" +
               $"Home: {(v.HomeId is { } h ? $"house #{h}" : "homeless")}\nLaws broken: {broken}";
    }

    private static string LawTooltip(LawId law, GameConfig c) => law switch
    {
        LawId.LimitOfChildren => $"Couples may have at most {c.Laws.ChildLimit} children together. Slows growth – if they obey.",
        LawId.NoStealing => "Food is shared fairly. Greedy villagers may steal anyway.",
        LawId.RestDay => c.Time.DaysPerYear * c.Time.HoursPerDay / (double)c.Time.SeasonsPerYear >= c.Time.HoursPerDay
            ? "Nobody works on the last day of each season. Happier, less productive."
            : "Nobody works on the last day of each year. Happier, less productive.",
        LawId.Worship => $"Daily worship at {c.Laws.WorshipHour:00}:00 raises faith (and your Divine Power).",
        _ => string.Empty,
    };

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
