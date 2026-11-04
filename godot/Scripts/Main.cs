using Godot;
using Spg.Core;
using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Runs;

namespace StopPlayingGod;

/// <summary>
/// Root of the main scene. Owns the current <see cref="GameSession"/>, advances it on a timer according to the
/// speed setting, wires Core events to visuals, and turns player input into Core commands. Contains no game
/// rules – everything that decides anything lives in Spg.Core.
/// </summary>
public sealed partial class Main : Node2D
{
    /// <summary>Selectable speeds (0 = paused).</summary>
    public static readonly double[] Speeds = [0, 0.5, 1, 2, 4];

    /// <summary>Time slows to this while the mouse hovers a villager, so they can be clicked.</summary>
    public const double HoverSpeed = 0.25;

    private const int MaxTicksPerFrame = 64;
    private const float TileSize = 32;

    private readonly GameConfig _config = ConfigLoader.LoadDefault();
    private Node2D _world = null!;
    private CameraRig _camera = null!;
    private TownView _town = null!;
    private FxLayer _worldFx = null!;
    private VillagersLayer _villagers = null!;
    private DayNight _dayNight = null!;
    private Hud _hud = null!;
    private ScreenFx _fx = null!;
    private HoverInfo _hover = null!;
    private VerdictScreen _verdict = null!;
    private TileMapping _map = new(TileSize);
    private double _tickAccumulator;
    private double _speedBeforePause = 1;
    private bool _dragging;

    /// <summary>
    /// In-game hours per real second at 1x (each tick is one hour). 0 = use <c>targets.ticksPerSecondAt1x</c>
    /// from balance.json, which is what the spiral timing is balanced against.
    /// </summary>
    [Export]
    public double TicksPerSecondAt1x { get; set; }

    /// <summary>0 = a new random seed per world; otherwise always this seed (handy for debugging).</summary>
    [Export]
    public long FixedSeed { get; set; }

    /// <summary>If &gt; 0, run exactly this many ticks every frame regardless of speed (smoke test / fast-forward).</summary>
    public int TurboTicksPerFrame { get; set; }

    /// <summary>Multiplier for screen-effect durations (the smoke test shortens them).</summary>
    public float FxTimeScale { get; set; } = 1;

    /// <summary>The chosen speed (0 = paused).</summary>
    public double Speed { get; private set; } = 1;

    /// <summary>The speed time actually runs at this frame (slowed while hovering a villager).</summary>
    public double EffectiveSpeed { get; private set; } = 1;

    public GameSession Session { get; private set; } = null!;

    public Simulation Sim => Session.Simulation;

    public bool IsShowingVerdict => _verdict.Showing;

    public VerdictScreen Verdict => _verdict;

    public VillagersLayer Villagers => _villagers;

    private double HoursPerSecondAt1x => TicksPerSecondAt1x > 0 ? TicksPerSecondAt1x : _config.Targets.TicksPerSecondAt1x;

    public override void _Ready()
    {
        _world = new Node2D { Name = "World" };
        AddChild(_world);
        _town = new TownView { Name = "TownView" };
        _worldFx = new FxLayer { Name = "WorldFx", TileSize = TileSize };
        _villagers = new VillagersLayer { Name = "Villagers" };
        _world.AddChild(_town);
        _world.AddChild(_villagers);
        _world.AddChild(_worldFx);
        _camera = new CameraRig { Name = "Camera", HudInset = new Vector2(Hud.SidePanelWidth, Hud.TopBarHeight) };
        AddChild(_camera);
        _camera.MakeCurrent();
        _dayNight = new DayNight { Name = "DayNight" };
        AddChild(_dayNight);

        _hud = new Hud { Name = "Hud", Config = _config };
        AddChild(_hud);
        _hover = new HoverInfo { Name = "HoverInfo" };
        AddChild(_hover);
        _fx = new ScreenFx { Name = "ScreenFx" };
        AddChild(_fx);
        _verdict = new VerdictScreen { Name = "VerdictScreen" };
        AddChild(_verdict);

        _hud.SpeedChosen += SetSpeed;
        _hud.LawToggled += (law, on) => Issue(new SetLawCommand(law, on));
        _hud.BlessRequested += UseBless;
        _hud.SmiteRequested += UseSmite;
        _hud.InspireRequested += UseInspire;
        _hud.ResetRequested += UseReset;
        _verdict.NewWorldRequested += () => StartNewRun();

        StartNewRun(FixedSeed == 0 ? null : FixedSeed);
    }

    /// <summary>Begins a fresh world (new seed unless one is given).</summary>
    public void StartNewRun(long? seed = null)
    {
        Session?.Dispose();
        var actualSeed = seed ?? (long)(Time.GetUnixTimeFromSystem() * 1000) ^ (long)Time.GetTicksUsec();
        Session = new GameSession(_config, actualSeed);
        _map = new TileMapping(TileSize);
        _town.Bind(Sim, _map, actualSeed);
        _villagers.Reset(_map);
        _villagers.HoursPerSecondAt1x = (float)HoursPerSecondAt1x;
        _villagers.Sync(Sim);
        _hud.Feed.Clear();
        _hud.Feed.Add($"A new world (seed {actualSeed}). Two people, one house.", Palette.Ambiguous);
        _verdict.HideVerdict();
        _tickAccumulator = 0;
        _camera.Frame(TownBounds(), instant: true);
        SubscribeVisuals();
        GD.Print($"New world, seed {actualSeed}");
    }

    public void SetSpeed(double speed)
    {
        if (speed == 0 && Speed != 0)
        {
            _speedBeforePause = Speed;
        }

        Speed = speed;
    }

    public void TogglePause() => SetSpeed(Speed == 0 ? _speedBeforePause : 0);

    public void UseBless() => Issue(new BlessCommand(TargetTile()));

    public void UseInspire() => Issue(new InspireCommand(TargetTile()));

    public void UseSmite()
    {
        if (_villagers.SelectedId is not { } id)
        {
            _hud.Feed.Add("Select a villager to smite.", Palette.Warning);
            return;
        }

        Issue(new SmiteCommand(id));
    }

    public void UseReset() => Issue(new ResetCommand());

    public override void _Process(double delta)
    {
        var sim = Sim;
        var mouse = GetViewport().GetMousePosition();
        var worldMouse = _villagers.GetLocalMousePosition();
        var overMap = IsOverMap(mouse);
        var hovered = overMap ? _villagers.HitTest(worldMouse, ClickRadius()) : null;
        _villagers.HoveredId = hovered;
        var hoverSlow = hovered is not null && Speed > HoverSpeed && TurboTicksPerFrame == 0;
        EffectiveSpeed = TurboTicksPerFrame > 0 ? 8 : hoverSlow ? HoverSpeed : Speed;

        if (!sim.State.RunEnded)
        {
            var ticks = 0;
            if (TurboTicksPerFrame > 0)
            {
                ticks = TurboTicksPerFrame;
            }
            else if (EffectiveSpeed > 0)
            {
                _tickAccumulator += delta * HoursPerSecondAt1x * EffectiveSpeed;
                ticks = Math.Min((int)_tickAccumulator, MaxTicksPerFrame);
                _tickAccumulator = Math.Min(_tickAccumulator - ticks, 1);
            }

            for (var i = 0; i < ticks && !sim.State.RunEnded; i++)
            {
                sim.Tick();
            }

            if (ticks > 0)
            {
                _villagers.Sync(sim);
                _town.QueueRedraw();
                _camera.Frame(TownBounds(), instant: false);
            }
        }

        _villagers.TimeScale = (float)EffectiveSpeed;
        _dayNight.SetHour(sim.Clock.HourOfDay(sim.State.Tick) + _tickAccumulator);
        _hover.Show(overMap ? Describe(hovered, worldMouse) : null, mouse);
        _hud.Refresh(sim, Speed, sim.Context.FindVillager(_villagers.SelectedId), hoverSlow);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_verdict.Showing)
        {
            return;
        }

        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } wheel:
                _camera.ZoomAt(1.15f, wheel.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } wheel:
                _camera.ZoomAt(1 / 1.15f, wheel.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right or MouseButton.Middle } drag:
                _dragging = drag.Pressed;
                break;
            case InputEventMouseMotion motion when _dragging:
                _camera.PanBy(motion.Relative);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }:
                _villagers.SelectAt(_villagers.GetLocalMousePosition(), ClickRadius());
                break;
            case InputEventKey { Pressed: true, Echo: false } key:
                if (!HandleKey(key.Keycode))
                {
                    return;
                }

                break;
            default:
                return;
        }

        GetViewport().SetInputAsHandled();
    }

    private bool HandleKey(Key key)
    {
        switch (key)
        {
            case Key.Space: TogglePause(); break;
            case Key.Key1: SetSpeed(0.5); break;
            case Key.Key2: SetSpeed(1); break;
            case Key.Key3: SetSpeed(2); break;
            case Key.Key4: SetSpeed(4); break;
            case Key.B: UseBless(); break;
            case Key.X: UseSmite(); break;
            case Key.I: UseInspire(); break;
            case Key.C: _camera.ResumeAuto(); _camera.Frame(TownBounds(), instant: false); break;
            case Key.L: _hud.ToggleLegend(); break;
            case Key.Escape: _villagers.Select(null); break;
            default: return false;
        }

        return true;
    }

    /// <summary>
    /// Queues a command. While paused, Core applies it at once without advancing time
    /// (<see cref="Simulation.ApplyPendingCommands"/>) – the presentation never decides how time passes.
    /// </summary>
    private void Issue(ICommand command)
    {
        if (Sim.State.RunEnded)
        {
            return;
        }

        Sim.Enqueue(command);
        if (Speed == 0 && TurboTicksPerFrame == 0)
        {
            Sim.ApplyPendingCommands();
            _villagers.Sync(Sim);
            _town.QueueRedraw();
        }
    }

    private TilePos TargetTile() =>
        Sim.Context.FindVillager(_villagers.SelectedId)?.Tile ?? Sim.Layout.Plaza;

    /// <summary>Generous click/hover radius: at least ~0.9 tile, and never less than ~24 screen pixels.</summary>
    private float ClickRadius() => Mathf.Max(TileSize * 0.9f, 24 / _camera.Zoom.X);

    private bool IsOverMap(Vector2 mouse)
    {
        var viewport = GetViewportRect().Size;
        return !_verdict.Showing && mouse.X < viewport.X - Hud.SidePanelWidth && mouse.Y > Hud.TopBarHeight && !_hud.IsOverOverlay(mouse);
    }

    /// <summary>The built-up area plus a margin – what the camera keeps in view.</summary>
    private Rect2 TownBounds()
    {
        var radius = (_town.TownRadiusTiles + 1.5f) * TileSize;
        var centre = _map.Centre(Sim.Layout.Centre);
        return new Rect2(centre - new Vector2(radius * 1.3f, radius), new Vector2(radius * 2.6f, radius * 2));
    }

    private string? Describe(int? villagerId, Vector2 worldPoint)
    {
        if (villagerId is { } id && Sim.Context.FindVillager(id) is { } v)
        {
            return $"{v.FullName} – {Sim.Context.YearsOld(v):0} ({v.Stage})\n{ActivityText(v.Activity)}\nClick to select (time slows while you aim).";
        }

        return _town.Describe(worldPoint);
    }

    private static string ActivityText(Activity a) => a switch
    {
        Activity.Eat => "Eating",
        Activity.Sleep => "Sleeping",
        Activity.GatherFood => "Gathering food in the fields",
        Activity.Build => "Building a house",
        Activity.Socialise => "Socialising",
        Activity.Reproduce => "Spending time with their partner",
        Activity.Worship => "Praying at the temple",
        Activity.StealFood => "Taking more than their share",
        _ => "Idle",
    };

    private void SubscribeVisuals()
    {
        var s = Session;
        var feed = _hud.Feed;
        string Name(int id) => Sim.Context.FindVillager(id)?.FullName ?? "someone";

        s.On<LawBroken>(e => _villagers.FlashLawBroken(e.VillagerId));
        s.On<VillagerSmitten>(e =>
        {
            _camera.Shake(10, 0.4f * FxTimeScale);
            _fx.FlashRed(0.18f);
            if (_villagers.PositionOf(e.VillagerId) is { } at)
            {
                _worldFx.Lightning(at);
            }

            feed.Add($"You smote {e.Name}.", Palette.Warning);
        });
        s.On<BlessingGiven>(e =>
        {
            _worldFx.Sparkles(_map.Centre(e.Centre), _config.DivinePower.BlessRadius * TileSize, new Color(1f, 0.85f, 0.35f), 90);
            feed.Add($"You blessed the land: +{e.Food:0} food, {e.VillagersTouched} rejoiced.", Palette.Good);
        });
        s.On<InspirationGiven>(e =>
        {
            _worldFx.Sparkles(_map.Centre(e.Centre), _config.DivinePower.InspireRadius * TileSize, new Color(0.55f, 0.75f, 1f), 70);
            feed.Add($"You inspired {e.VillagersTouched} villagers.", Palette.Good);
        });
        s.On<LawChanged>(e => feed.Add(
            $"Decree: {TownActionKinds.LawName(e.Law)} is {(e.Enabled ? "now law" : "repealed")}." + (e.FaithLost > 0.001 ? " Faith wavers." : string.Empty),
            Palette.Ambiguous));
        s.On<CommandRejected>(e => feed.Add(e.Reason, Palette.Warning));
        s.On<VillagerBorn>(e =>
        {
            if (Sim.State.Population <= 25)
            {
                feed.Add($"{Name(e.VillagerId)} was born.");
            }
        });
        s.On<VillagerArrived>(e => feed.Add($"A wanderer, {Name(e.VillagerId)}, settled in town."));
        s.On<VillagerDied>(e =>
        {
            if (e.Cause is DeathCause.Starvation or DeathCause.OldAge && Sim.State.Population <= 40)
            {
                feed.Add($"{e.Name} died ({e.Cause}).");
            }
        });
        s.On<HouseBuilt>(_ => feed.Add($"A new house was built ({Sim.State.Houses.Count} houses for {Sim.State.Population} people)."));
        s.On<HouseBurned>(e =>
        {
            _fx.FlashRed(0.3f);
            _worldFx.Fire(_map.Centre(e.Tile) + new Vector2(0, TileSize * 0.2f), 7 * FxTimeScale);
            feed.Add(e.Deaths > 0 ? $"A house burned down. {e.Deaths} died." : "A house burned down.", Palette.Warning);
        });
        s.On<RiotBroke>(e =>
        {
            _fx.FlashRed(0.35f);
            _camera.Shake(5, 0.3f * FxTimeScale);
            _worldFx.Riot(_map.Centre(Sim.Layout.Plaza));
            feed.Add(e.Deaths > 0 ? $"Riot! {e.Deaths} died in the streets." : "Riot in the streets!", Palette.Warning);
        });
        s.On<DefianceSpread>(_ => feed.Add("Defiance spreads – nobody cares for your laws now.", Palette.Warning));
        s.On<ChaosThresholdCrossed>(e =>
        {
            if (e.Rising)
            {
                feed.Add($"Chaos rises past {e.Level:0}.", Palette.Warning);
            }
        });
        s.On<TownLost>(_ => feed.Add("The town is lost. Only you can end this.", Palette.Warning));
        s.On<TownRecovered>(_ => feed.Add("The town pulls back from the brink – for now.", Palette.Ambiguous));
        s.On<VerdictDelivered>(e =>
        {
            var path = RunArchive.Save(e.Summary);
            GD.Print($"Run ended: {e.Verdict.Outcome} – {e.Verdict.Title}" + (path is null ? string.Empty : $" (saved {path})"));
            _fx.WhiteFade(() => _verdict.ShowVerdict(e.Verdict, e.Summary), 1.2f * FxTimeScale);
        });
    }
}
