using System.Globalization;
using Godot;
using Spg.Core;
using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Runs;
using Spg.Core.Text;

namespace StopPlayingGod;

/// <summary>
/// Root of the main scene. Owns the current <see cref="GameSession"/>, advances it on a timer according to the
/// speed setting, wires Core events to visuals, and turns player input into Core commands. Contains no game
/// rules – everything that decides anything lives in Spg.Core.
/// </summary>
public sealed partial class Main : Node2D
{
    private const int MaxTicksPerFrame = 64;

    /// <summary>Up to this many people the feed also tells who gossips and quarrels, as it tells every death.</summary>
    private const int SmallTown = 40;

    /// <summary>Up to this many people it still names who fights and which families are at odds; later that is daily life.</summary>
    private const int KnownFeudsTown = 120;

    /// <summary>How wide a blessing or inspiration of one villager shows.</summary>
    private const float OneRadius = 1.5f * TileSize;

    public const float TileSize = 32;

    private readonly GameConfig _config = ConfigLoader.LoadDefault();
    private TextureRect _mapRect = null!;
    private SubViewport _mapViewport = null!;
    private Node2D _world = null!;
    private CameraRig _camera = null!;
    private TownView _town = null!;
    private FxLayer _worldFx = null!;
    private FxGlow _fxGlow = null!;
    private EmoteLayer _emotes = null!;
    private TieLines _tieLines = null!;
    private EmoteTriggers _emoteTriggers = new();
    private AnswerEffects _answers = new();
    private LostLook _lostLook = null!;
    private readonly GameClock _clock = new();
    private VillagersLayer _villagers = null!;
    private PrayerLights _prayerLights = null!;
    private DayNight _dayNight = null!;
    private Node2D _sorted = null!;
    private MapBadges _badges = null!;
    private VillagerArt _villagerArt = null!;
    private Hud _hud = null!;
    private ScreenFx _fx = null!;
    private HoverInfo _hover = null!;
    private VerdictScreen _verdict = null!;
    private TileMapping _map = new(TileSize);
    private double _tickAccumulator;
    private double _speedBeforePause;
    private bool _dragging;
    private int? _hoveredHouse;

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

    /// <summary>Where the playtest log writes (tests point it at their own folder before the scene enters the tree).</summary>
    public string PlaytestFolder { get; set; } = PlaytestTap.DefaultFolder;

    /// <summary>Forces the playtest log on or off; null = ui.cfg and the command line decide (D88).</summary>
    public bool? PlaytestEnabled { get; set; }

    /// <summary>
    /// Where finished runs are archived (<see cref="RunArchive"/>); null = nowhere. Normal play keeps user://runs; test
    /// scenes set null (or a folder of their own) before the scene enters the tree, so a test run never writes into the
    /// player's runs (D94). <c>-- --no-archive</c> or <c>-- --archive-dir &lt;path&gt;</c> on the command line override it.
    /// </summary>
    public string? ArchiveFolder { get; set; } = RunArchive.Folder;

    /// <summary>The file the last finished run was archived to, or null if it was not archived.</summary>
    public string? LastArchivePath { get; private set; }

    /// <summary>
    /// Multiplier for the screen-level juice that runs in real seconds (camera shake, the white fade); the tests shorten
    /// them. World effects and emotes follow game time instead (<see cref="Clock"/>, D93).
    /// </summary>
    public float FxTimeScale { get; set; } = 1;

    /// <summary>The chosen speed (0 = paused).</summary>
    public double Speed { get; private set; }

    /// <summary>The speed time actually runs at this frame (slowed while hovering a villager).</summary>
    public double EffectiveSpeed { get; private set; } = 1;

    public GameSession Session { get; private set; } = null!;

    public Simulation Sim => Session.Simulation;

    public bool IsShowingVerdict => _verdict.Showing;

    public VerdictScreen Verdict => _verdict;

    public VillagersLayer Villagers => _villagers;

    /// <summary>The crisp count and "+N" badges over the map.</summary>
    public MapBadges Badges => _badges;

    /// <summary>The y-sorted world node (trees, buildings, people).</summary>
    public Node2D Sorted => _sorted;

    public PrayerLights PrayerLights => _prayerLights;

    /// <summary>Fire, smoke, lightning, sparkles, beams and torches (D93).</summary>
    public FxLayer Fx => _worldFx;

    /// <summary>The emote balloons and the selection marker (D93).</summary>
    public EmoteLayer Emotes => _emotes;

    public TieLines TieLines => _tieLines;

    /// <summary>The desaturated look of a lost town (D93).</summary>
    public LostLook LostLook => _lostLook;

    /// <summary>Game time for the presentation: what effects and emotes live by.</summary>
    public GameClock Clock => _clock;

    /// <summary>Screen rectangle of the map (the smoke test checks the demand rail stays below it).</summary>
    public Rect2 MapRect => _mapRect.GetGlobalRect();

    /// <summary>The art (D89–D91): every game thing → picture, loaded once.</summary>
    public SpriteCatalog Catalog { get; private set; } = null!;

    public TownView Town => _town;

    public AnswerEffects Answers => _answers;

    /// <summary>Physical pixels per logical pixel of the window (1.5 at 1920×1080): the map renders at physical pixels.</summary>
    public float MapPixelScale { get; private set; } = 1;

    /// <summary>The map viewport's render size in physical pixels (the smoke test compares it with the map's size on screen).</summary>
    public Vector2I MapViewportSize => _mapViewport.Size;

    public Hud Hud => _hud;

    public CameraRig Camera => _camera;

    /// <summary>The local playtest log (D88); it only observes the events below.</summary>
    public PlaytestTap Playtest { get; private set; } = null!;

    /// <summary>A new world began (after the old session was disposed).</summary>
    public event Action<GameSession>? RunStarted;

    /// <summary>The chosen speed changed (0 = paused).</summary>
    public event Action<double>? SpeedChanged;

    /// <summary>A player command was handed to Core (before Core accepts or refuses it).</summary>
    public event Action<ICommand>? CommandIssued;

    /// <summary>The inspector now shows this villager (null = nobody), and how they were picked ("map", "board", "find", "deselect").</summary>
    public event Action<int?, string>? VillagerInspected;

    /// <summary>The house under the mouse changed (null = none). Raised on change only.</summary>
    public event Action<int?>? HoveredHouseChanged;

    /// <summary>Seconds the screen takes to turn white before the Verdict.</summary>
    public const float VerdictFadeSeconds = 1.2f;

    /// <summary>The whole Verdict is now on screen.</summary>
    public event Action? VerdictShown;

    /// <summary>In-game hours per real second at 1× actually used.</summary>
    public double HoursPerSecondAt1x => TicksPerSecondAt1x > 0 ? TicksPerSecondAt1x : _config.Targets.TicksPerSecondAt1x;

    public override void _Ready()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; // "0.5", not "0,5", whatever this machine speaks
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        Speed = _config.Presentation.Speeds[_config.Presentation.DefaultSpeedIndex];
        _speedBeforePause = Speed;
        ArchiveFolder = RunArchive.FolderFromCommandLine(ArchiveFolder);
        UiTheme.Apply(GetTree().Root);
        WindowLimits.Apply(GetTree().Root);

        Catalog = SpriteCatalog.Load();
        var problems = Catalog.Validate();
        if (problems.Count > 0)
        {
            throw new InvalidOperationException($"The sprite catalog is incomplete: {string.Join("; ", problems)}");
        }

        _villagerArt = new VillagerArt(Catalog);
        GD.Print($"Sprite catalog: {Catalog.Keys.Count()} sprites loaded, villager shader ready");

        // The map renders into its own viewport that ends at the side panel and below the top bar, so no part of the
        // valley is ever hidden behind the HUD. Input is handled here and mapped into it (MouseFilter Ignore). The
        // viewport is sized in PHYSICAL pixels (logical size × window scale, see FitMapViewport) and shown 1:1 by a
        // TextureRect, so pixel art stays crisp at 1920×1080 too (D91); nearest filtering and 2D snapping apply to the
        // map only, no project setting changes.
        var mapLayer = new CanvasLayer { Name = "MapLayer", Layer = -1 };
        AddChild(mapLayer);
        _mapViewport = new SubViewport
        {
            Name = "MapViewport",
            Size = new Vector2I(980, 536),
            HandleInputLocally = false,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest,
            Snap2DTransformsToPixel = true,
            Snap2DVerticesToPixel = true,
        };
        mapLayer.AddChild(_mapViewport);
        _mapRect = new TextureRect
        {
            Name = "Map",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Texture = _mapViewport.GetTexture(),
        };
        _mapRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _mapRect.OffsetTop = Hud.TopBarHeight;
        _mapRect.OffsetRight = -Hud.SidePanelWidth;
        _mapRect.OffsetBottom = -DemandRail.Height; // the demand rail lives below the map, never over it
        mapLayer.AddChild(_mapRect);

        _world = new Node2D { Name = "World" };
        _mapViewport.AddChild(_world);
        _town = new TownView { Name = "TownView" };
        _worldFx = new FxLayer { Name = "WorldFx" };
        _villagers = new VillagersLayer { Name = "Villagers" };
        // Trees, buildings and people sort by where they meet the ground, so a house hides who stands behind it (D92).
        _sorted = new Node2D { Name = "Sorted", YSortEnabled = true };
        _world.AddChild(_town);
        _world.AddChild(_sorted);
        _world.AddChild(_villagers);
        _world.AddChild(_worldFx);
        _camera = new CameraRig { Name = "Camera" };
        _mapViewport.AddChild(_camera);
        _camera.MakeCurrent();
        _dayNight = new DayNight { Name = "DayNight" };
        _mapViewport.AddChild(_dayNight);

        // Above the world: the lost-town shade (layer 1), then light and balloons that follow the camera but are not
        // darkened by the night or greyed by the lost look (layer 2, D93).
        _lostLook = new LostLook { Name = "LostLook" };
        _lostLook.Setup(Catalog.Tint(SpriteKeys.LostTint));
        _mapViewport.AddChild(_lostLook);
        var overlay = new CanvasLayer { Name = "MapOverlay", Layer = 2, FollowViewportEnabled = true };
        _fxGlow = new FxGlow { Name = "FxGlow" };
        _emotes = new EmoteLayer { Name = "Emotes" };
        _tieLines = new TieLines { Name = "TieLines" };
        overlay.AddChild(_fxGlow);
        overlay.AddChild(_tieLines); // under the balloons
        overlay.AddChild(_emotes);
        _mapViewport.AddChild(overlay);

        // Counts and "+N" badges: crisp text in the map viewport's own pixels, above the night tint (D92).
        var badgeLayer = new CanvasLayer { Name = "MapBadges", Layer = 3 };
        _badges = new MapBadges { Name = "Badges" };
        badgeLayer.AddChild(_badges);
        _mapViewport.AddChild(badgeLayer);

        // Above the map (and its night tint), below the HUD.
        _prayerLights = new PrayerLights { Name = "PrayerLights" };
        _prayerLights.Bind(Catalog);
        AddChild(_prayerLights);

        _hud = new Hud { Name = "Hud", Config = _config, Catalog = Catalog };
        AddChild(_hud);
        _hover = new HoverInfo { Name = "HoverInfo" };
        AddChild(_hover);
        _fx = new ScreenFx { Name = "ScreenFx" };
        AddChild(_fx);
        _verdict = new VerdictScreen { Name = "VerdictScreen", Catalog = Catalog };
        AddChild(_verdict);
        Playtest = new PlaytestTap { Name = "PlaytestTap", Host = this };
        AddChild(Playtest);

        _hud.SpeedChosen += SetSpeed;
        _hud.LawToggled += (law, on) => Issue(new SetLawCommand(law, on));
        _hud.BlessRequested += UseBless;
        _hud.SmiteRequested += UseSmite;
        _hud.InspireRequested += UseInspire;
        _hud.ResetRequested += UseReset;
        _hud.VillagerChosen += id => SelectVillager(id, Spg.Playtest.PlaytestNames.ByBoard);
        _hud.SubjectFound += id => SelectVillager(id, Spg.Playtest.PlaytestNames.ByFind);
        _hud.AnswerRequested += (id, option) => Issue(new AnswerDemandCommand(id, option));
        _verdict.NewWorldRequested += () => BeginNewWorld();
        _verdict.ValleyOver += () => _fx.WhiteFade(_verdict.Open, VerdictFadeSeconds * FxTimeScale);
        _verdict.Completed += () => VerdictShown?.Invoke();

        FitMapViewport();
        StartNewRun(FixedSeed == 0 ? null : FixedSeed);
    }

    /// <summary>Begins a fresh world (new seed unless one is given).</summary>
    /// <summary>
    /// "Begin a new world" on the Verdict: a fresh run that runs at the default speed (1×), like a fresh launch – even
    /// when the old run ended paused, which THE RESET allows (QA B05, D99).
    /// </summary>
    public void BeginNewWorld(long? seed = null)
    {
        StartNewRun(seed);
        var presentation = _config.Presentation;
        SetSpeed(presentation.Speeds[presentation.DefaultSpeedIndex]);
    }

    public void StartNewRun(long? seed = null)
    {
        Session?.Dispose();
        var actualSeed = seed ?? (long)(Time.GetUnixTimeFromSystem() * 1000) ^ (long)Time.GetTicksUsec();
        Session = new GameSession(_config, actualSeed);
        _map = new TileMapping(TileSize, Catalog.TilePixels);
        _clock.Restart(Sim.State.Tick);
        _town.Bind(Sim, _map, actualSeed, Catalog, _sorted);
        _villagers.Reset(_map, _villagerArt, _sorted, Sim.Layout.Height, Sim.Layout.Centre.Y, _clock);
        _worldFx.Bind(Catalog, _map, _clock, _town.Buildings, _villagers, _fxGlow);
        _emotes.Bind(Catalog, _map, _clock, _villagers, new MapEmoteAnchors(_villagers, _town.Buildings));
        _tieLines.Bind(Sim, _villagers, _map);
        _lostLook.Show(false);
        _badges.Bind(_town.Buildings, _villagers.Crowds);
        _villagers.Sync(Sim);
        _hud.Feed.Clear();
        _hud.Board.Clear();
        _hud.Feed.Add($"A new world (seed {actualSeed}). Two people, one house.", Palette.Ambiguous);
        _verdict.HideVerdict();
        _tickAccumulator = 0;
        _camera.Configure(_town.Valley, _town.Valley.GrowIndividual(TerrainPlan.BorderX * TileSize, TerrainPlan.BorderY * TileSize, TerrainPlan.BorderX * TileSize, TerrainPlan.BorderY * TileSize),
            _map.ArtScale, (TerrainPlan.Meadow + 1) * TileSize);
        SubscribeVisuals();
        _emoteTriggers = new EmoteTriggers();
        _emoteTriggers.Bind(Session, _emotes, _villagers, _worldFx);
        _answers = new AnswerEffects();
        _answers.Bind(Session, _emotes, _villagers, _worldFx, _map);
        _hoveredHouse = null;
        GD.Print($"New world, seed {actualSeed}");
        RunStarted?.Invoke(Session);
    }

    public void SetSpeed(double speed)
    {
        if (speed == 0 && Speed != 0)
        {
            _speedBeforePause = Speed;
        }

        var changed = speed != Speed;
        Speed = speed;
        if (changed)
        {
            SpeedChanged?.Invoke(speed);
        }
    }

    public void TogglePause() => SetSpeed(Speed == 0 ? _speedBeforePause : 0);

    public void UseBless(bool one = false) => Use(one, id => new BlessVillagerCommand(id), "bless", new BlessCommand(TargetTile()));

    public void UseInspire(bool one = false) => Use(one, id => new InspireVillagerCommand(id), "inspire", new InspireCommand(TargetTile()));

    /// <summary>The area power, or the same power on the selected villager alone.</summary>
    private void Use(bool one, Func<int, ICommand> onOne, string verb, ICommand onArea)
    {
        if (one && _villagers.SelectedId is null)
        {
            _hud.Feed.Add($"Select a villager to {verb}.", Palette.Warning);
            return;
        }

        Issue(one ? onOne(_villagers.SelectedId!.Value) : onArea);
    }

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
        FitMapViewport();
        var mouse = GetViewport().GetMousePosition();
        var worldMouse = MapPoint(mouse);
        var overMap = IsOverMap(mouse);

        // Slow down only while the cursor is actually on a villager (tight radius); speed returns the moment it leaves.
        var hovered = overMap ? _villagers.HitTest(worldMouse, HoverRadius()) : null;
        _villagers.HoveredId = hovered;
        var hoverSpeed = Speed * _config.Presentation.HoverSpeed;
        EffectiveSpeed = TurboTicksPerFrame > 0 ? 8 : hovered is not null ? hoverSpeed : Speed;

        var ticks = 0;
        if (!sim.State.RunEnded)
        {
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
        }

        _clock.Advance(sim.State.Tick + (sim.State.RunEnded ? 0 : _tickAccumulator));
        _dayNight.SetHour(sim.Clock.HourOfDay(sim.State.Tick) + _tickAccumulator);
        var tint = _dayNight.Color;
        _town.Buildings.WindowGlow = new Color(1 / Mathf.Max(0.05f, tint.R), 1 / Mathf.Max(0.05f, tint.G), 1 / Mathf.Max(0.05f, tint.B));
        _town.Buildings.Lost = sim.State.IsLost;
        _lostLook.Show(sim.State.IsLost);
        _emotes.Modulate = sim.State.IsLost ? Catalog.Tint(SpriteKeys.LostTint) : Colors.White; // balloons sit above the grey shader
        _tieLines.Modulate = _emotes.Modulate;
        _emotes.Hushed = _emoteTriggers.Hushed; // no music or hearts over a lost town or a riot (D94)
        _worldFx.Night = Mathf.Clamp((1 - tint.Luminance) * 2, 0, 1);
        _villagers.AtOnce = TurboTicksPerFrame > 0;
        if (ticks > 0)
        {
            _villagers.Sync(sim);
            _town.Sync();
            _emoteTriggers.AfterTicks();
            _answers.AfterTicks();
        }

        _villagers.TimeScale = (float)EffectiveSpeed;
        _emotes.View = VisibleWorld();
        PlacePrayerLights(sim);
        _hover.Show(overMap ? Describe(hovered, worldMouse) : null, mouse);
        var house = overMap && hovered is null ? _town.HouseAt(worldMouse) : null;
        if (house != _hoveredHouse)
        {
            _hoveredHouse = house;
            HoveredHouseChanged?.Invoke(house);
        }

        _camera.InputEnabled = !_verdict.Showing;
        _hud.CrowdPosition = _villagers.SelectedInCrowd();
        _hud.Refresh(sim, Speed, sim.Context.FindVillager(_villagers.SelectedId));
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_verdict.Showing)
        {
            return;
        }

        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } wheel when IsOverMap(wheel.Position):
                _camera.StepZoom(1, ToMapPixels(wheel.Position));
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } wheel when IsOverMap(wheel.Position):
                _camera.StepZoom(-1, ToMapPixels(wheel.Position));
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right or MouseButton.Middle } drag:
                _dragging = drag.Pressed;
                break;
            case InputEventMouseMotion motion when _dragging:
                _camera.PanBy(motion.Relative);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click when IsOverMap(click.Position):
                ClickMap(click.Position);
                break;
            case InputEventKey { Pressed: true, Echo: false } key:
                if (!HandleKey(key.Keycode, key.ShiftPressed))
                {
                    return;
                }

                break;
            default:
                return;
        }

        GetViewport().SetInputAsHandled();
    }

    /// <summary>Handles exactly the keys in <see cref="KeyBindings"/> (which every UI hint is built from).</summary>
    private bool HandleKey(Key key, bool one)
    {
        var speeds = _config.Presentation.Speeds;
        var speedIndex = KeyBindings.SpeedIndex(key);
        if (speedIndex >= 0 && speedIndex < speeds.Count)
        {
            SetSpeed(speeds[speedIndex]);
            return true;
        }

        switch (key)
        {
            case KeyBindings.Pause: TogglePause(); break;
            case KeyBindings.Bless: UseBless(one); break;
            case KeyBindings.Smite: UseSmite(); break;
            case KeyBindings.Inspire: UseInspire(one); break;
            case KeyBindings.Recentre: _camera.ShowValley(instant: false); break;
            case KeyBindings.Legend: _hud.ToggleLegend(); break;
            case KeyBindings.Board: _hud.ToggleBoard(); break;
            case KeyBindings.Deselect:
                _villagers.Select(null);
                VillagerInspected?.Invoke(null, Spg.Playtest.PlaytestNames.Deselect);
                break;
            default: return false;
        }

        return true;
    }

    /// <summary>
    /// Selects a villager picked on the board or with a prayer card's Find button exactly as a click on the map does (inspector, highlight) and glides the
    /// camera to them, since they may be off screen. Nothing else: Smite still needs the Smite button or key.
    /// </summary>
    public void SelectVillager(int id, string how = Spg.Playtest.PlaytestNames.ByBoard)
    {
        if (Sim.Context.FindVillager(id) is null)
        {
            return;
        }

        _villagers.Select(id);
        VillagerInspected?.Invoke(id, how);
        if (_villagers.PositionOf(id) is { } at)
        {
            _camera.FocusOn(at);
        }
    }

    /// <summary>
    /// Hands a command to Core: queued for the next tick while time runs, or – while paused – given to
    /// <see cref="Simulation.IssueWhilePaused"/>, where Core refuses everything but THE RESET and leaves anything issued
    /// before the pause queued (D98). The presentation never decides how time passes or what a pause allows.
    /// </summary>
    private void Issue(ICommand command)
    {
        if (Sim.State.RunEnded)
        {
            return;
        }

        CommandIssued?.Invoke(command);
        if (Speed == 0 && TurboTicksPerFrame == 0)
        {
            Sim.IssueWhilePaused(command);
            _villagers.Sync(Sim);
            _town.Sync();
            return;
        }

        Sim.Enqueue(command);
    }

    private TilePos TargetTile() =>
        Sim.Context.FindVillager(_villagers.SelectedId)?.Tile ?? Sim.Layout.Plaza;

    /// <summary>Generous click radius: at least ~0.9 tile, and never less than ~24 screen pixels.</summary>
    private float ClickRadius() => Mathf.Max(TileSize * 0.9f, 24 / _camera.ScreenZoom);

    /// <summary>"On the villager": roughly their body, at least ~12 screen pixels – the area that slows time.</summary>
    private float HoverRadius() => Mathf.Max(TileSize * 0.42f, 12 / _camera.ScreenZoom);

    private bool IsOverMap(Vector2 mouse) =>
        !_verdict.Showing && _mapRect.GetGlobalRect().HasPoint(mouse) && !_hud.IsOverOverlay(mouse);

    /// <summary>
    /// A left click on the map at <paramref name="screen"/>: selects the villager there (or clears the selection) and
    /// shows them in the inspector. Returns who is selected now. Houses have no selection; their tooltip is the hover.
    /// </summary>
    public int? ClickMap(Vector2 screen)
    {
        var picked = _villagers.SelectAt(MapPoint(screen), ClickRadius());
        VillagerInspected?.Invoke(picked, Spg.Playtest.PlaytestNames.ByMap);
        return picked;
    }

    /// <summary>The house under a screen point – any of its 2 × 2 tiles (what the hover tooltip and the playtest log use).</summary>
    public int? HouseAtScreen(Vector2 screen) => _town.HouseAt(MapPoint(screen));

    /// <summary>World pixels → screen (logical) pixels.</summary>
    public Vector2 WorldToScreen(Vector2 world) =>
        TileMapping.WorldToScreen(world, _mapViewport.GetCanvasTransform(), _mapRect.GetGlobalRect().Position, MapPixelScale);

    /// <summary>
    /// Keeps the map viewport at the PHYSICAL size of its rectangle (logical size × window scale), so one rendered pixel
    /// is one screen pixel at every window size – under canvas_items stretch a viewport sized in logical pixels is
    /// rendered at 980×536 and scaled up 1.5× at 1920×1080, which blurs or doubles art pixels (D91).
    /// </summary>
    private void FitMapViewport()
    {
        var window = GetWindow();
        var visible = GetViewport().GetVisibleRect().Size;
        MapPixelScale = visible.X > 0 ? Mathf.Max(0.01f, window.Size.X / visible.X) : 1;
        var logical = _mapRect.Size;
        var size = new Vector2I(Mathf.Max(1, Mathf.FloorToInt((logical.X * MapPixelScale) + 0.01f)), Mathf.Max(1, Mathf.FloorToInt((logical.Y * MapPixelScale) + 0.01f)));
        if (_mapViewport.Size != size)
        {
            _mapViewport.Size = size;
        }

        _camera.PixelScale = MapPixelScale;
        _badges.PixelScale = MapPixelScale;
    }

    /// <summary>Tells <see cref="PrayerLights"/> where on screen the villagers with an open prayer are right now.</summary>
    private void PlacePrayerLights(Simulation sim)
    {
        var mapRect = _mapRect.GetGlobalRect();
        _prayerLights.Begin(mapRect, PrayerLights.Radius(TileSize, _camera.ScreenZoom));
        if (_verdict.Showing)
        {
            return;
        }

        var toScreen = _mapViewport.GetCanvasTransform();
        foreach (var demand in sim.State.Demands.Open)
        {
            if (demand.SubjectId is { } subject && _villagers.PositionOf(subject) is { } feet)
            {
                _prayerLights.Add(TileMapping.WorldToScreen(feet + new Vector2(0, -TileSize * 1.05f), toScreen, mapRect.Position, MapPixelScale));
            }
        }
    }

    /// <summary>The part of the world the map shows right now (world pixels).</summary>
    /// <summary>The part of the world the map shows now.</summary>
    public Rect2 VisibleWorld()
    {
        var inverse = _mapViewport.GetCanvasTransform().AffineInverse();
        var from = inverse * Vector2.Zero;
        var to = inverse * new Vector2(_mapViewport.Size.X, _mapViewport.Size.Y);
        return new Rect2(from, to - from).Abs();
    }

    /// <summary>Screen point → physical pixel inside the map viewport.</summary>
    private Vector2 ToMapPixels(Vector2 screen) => (screen - _mapRect.GetGlobalRect().Position) * MapPixelScale;

    /// <summary>Screen point → world (tile-pixel) coordinates of the map.</summary>
    private Vector2 MapPoint(Vector2 screen) =>
        TileMapping.ScreenToWorld(screen, _mapViewport.GetCanvasTransform(), _mapRect.GetGlobalRect().Position, MapPixelScale);

    private string? Describe(int? villagerId, Vector2 worldPoint)
    {
        if (villagerId is { } id && Sim.Context.FindVillager(id) is { } v)
        {
            return $"{v.FullName} – {Counted.Of(Math.Floor(Sim.Context.YearsOld(v)), "year", "years")} ({v.Stage})\n{ActivityText(v.Activity)}\nClick to select (time slows while you aim).";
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
        Activity.Mourn => "Mourning at the temple",
        Activity.StealFood => "Taking more than their share",
        _ => "Idle",
    };

    /// <summary>
    /// What Core's <c>HouseBurned</c> shows (also what the SmokeTest drives): a red flash and the plot burning, then a
    /// ruin; the fire and smoke are <see cref="FxLayer"/>'s, read from the ruin while it lasts.
    /// </summary>
    public void ShowHouseBurned(TilePos plot, long tick)
    {
        _fx.FlashRed(0.3f);
        _town.HouseBurned(plot, tick);
    }

    /// <summary>What people are talking about.</summary>
    private static string TaleText(TaleSpread e) => e.Kind switch
    {
        TaleKind.Theft => $"People whisper that {e.SubjectName} steals.",
        TaleKind.Death => $"Word of how {e.SubjectName} died goes round.",
        TaleKind.Pardon => $"People talk of how {e.SubjectName} was let off.",
        _ => $"{e.SubjectName} tells friends of your mercy.",
    };

    private void SubscribeVisuals()
    {
        var s = Session;
        var feed = _hud.Feed;
        string Name(int id) => Sim.Context.FindVillager(id)?.FullName ?? "someone";

        s.On<VillagerSmitten>(e =>
        {
            _camera.Shake(10, 0.4f * FxTimeScale);
            _fx.FlashRed(0.18f);
            if (_villagers.PositionOf(e.VillagerId) is { } at)
            {
                _worldFx.Smite(at);
            }

            feed.Add($"You smote {e.Name}.", Palette.Warning);
        });
        s.On<BlessingGiven>(e =>
        {
            if (e.VillagerId is { } one)
            {
                _worldFx.Bless(_villagers.PositionOf(one) ?? _map.Centre(e.Centre), OneRadius);
                feed.Add($"You blessed {Name(one)}{(e.VillagersTouched > 1 ? " and their house" : string.Empty)}.", Palette.Good);
                return;
            }

            _worldFx.Bless(_map.Centre(e.Centre), _config.DivinePower.BlessRadius * TileSize);
            if (e.Food > 0) // peace between two families is a blessing without bread, and its card has its own line
            {
                feed.Add($"You blessed the land: +{e.Food:0} food, {e.VillagersTouched} rejoiced.", Palette.Good);
            }
        });
        s.On<InspirationGiven>(e =>
        {
            if (e.VillagerId is { } one)
            {
                _worldFx.Inspire(_villagers.PositionOf(one) ?? _map.Centre(e.Centre), OneRadius);
                feed.Add($"You inspired {Name(one)}.", Palette.Good);
                return;
            }

            _worldFx.Inspire(_map.Centre(e.Centre), _config.DivinePower.InspireRadius * TileSize);
            feed.Add($"You inspired {Counted.Of(e.VillagersTouched, "villager", "villagers")}.", Palette.Good);
        });
        s.On<LawChanged>(e => feed.Add(
            $"Decree: {_config.Laws.Get(e.Law).Name} is {(e.Enabled ? "now law" : "repealed")}." + (e.FaithLost > 0.001 ? " Faith wavers." : string.Empty),
            Palette.Ambiguous));
        s.On<CommandRejected>(e =>
        {
            if (e.Reason.Length > 0)
            {
                feed.Add(e.Reason, Palette.Warning);
            }
        });

        // Prayers: the town's own words. Granted and lapsed lines look the same whether it was a need or a whim.
        s.On<PetitionRaised>(e => feed.Add($"{e.Title}: “{e.Speech}”", Palette.Ambiguous));
        s.On<PetitionGranted>(e => feed.Add(e.Outcome, Palette.Good));
        s.On<PetitionLapsed>(e => feed.Add(e.Outcome, Palette.TextDim));

        // The town's own stories, never numbers. Everyday ones only while the town is small enough to know the names.
        s.On<TaleSpread>(e =>
        {
            if (e.Kind != TaleKind.Theft || Sim.State.Population <= SmallTown)
            {
                feed.Add(TaleText(e), Palette.TextDim);
            }
        });
        s.On<MealGiven>(e =>
        {
            if (e.PreventedTheft && Sim.State.Population <= SmallTown)
            {
                feed.Add($"{Name(e.GiverId)} fed {Name(e.ReceiverId)}, who was off to steal.", Palette.TextDim);
            }
        });
        s.On<DefianceStirred>(e =>
        {
            if (Sim.State.Population <= SmallTown)
            {
                feed.Add($"{Name(e.LeaderId)} turns {Name(e.FriendId)} against your laws.", Palette.TextDim);
            }
        });
        s.On<ProphetRose>(e => feed.Add($"{Name(e.VillagerId)} begins to speak in your name.", Palette.Ambiguous));
        s.On<Quarrelled>(e =>
        {
            if (Sim.State.Population <= (e.Fight ? KnownFeudsTown : SmallTown))
            {
                feed.Add(e.Fight ? $"{Name(e.HolderId)} and {Name(e.TargetId)} came to blows." : $"{Name(e.HolderId)} quarrelled with {Name(e.TargetId)}.", Palette.TextDim);
            }
        });
        s.On<FeudBegan>(e =>
        {
            if (Sim.State.Population <= KnownFeudsTown)
            {
                feed.Add($"Bad blood between {e.AName} and {e.BName}.", Palette.Warning);
            }
        });

        // Trials, strangers and the social cards: the claim when they come, what was done when they close. Never right or wrong.
        s.On<DemandRaised>(e =>
        {
            if (e.Kind != Petition.KindName)
            {
                feed.Add($"{e.Title} “{e.Speech}”", Palette.Ambiguous);
            }
        });
        s.On<DemandAnswered>(e =>
        {
            if (e.Kind != Petition.KindName && e.Outcome.Length > 0)
            {
                feed.Add(e.Outcome, Palette.Good);
            }
        });
        s.On<DemandTimedOut>(e =>
        {
            if (e.Kind != Petition.KindName && e.Outcome.Length > 0)
            {
                feed.Add(e.Outcome, Palette.TextDim);
            }
        });
        s.On<EchoFired>(e => feed.Add(e.Text, Palette.Warning));
        s.On<VillagerBorn>(e =>
        {
            if (Sim.State.Population <= 25)
            {
                feed.Add($"{Name(e.VillagerId)} was born.");
            }
        });
        s.On<VillagerArrived>(e =>
        {
            if (!e.Invited)
            {
                feed.Add($"A wanderer, {Name(e.VillagerId)}, settled in town.");
            }
        });
        s.On<VillagerDied>(e =>
        {
            if (e.Cause is DeathCause.Starvation or DeathCause.OldAge && Sim.State.Population <= SmallTown)
            {
                feed.Add($"{e.Name} died ({e.Cause}).");
            }
        });
        s.On<HouseBuilt>(_ => feed.Add($"A new house was built ({Counted.Of(Sim.State.Houses.Count, "house", "houses")} for {Counted.Of(Sim.State.Population, "person", "people")})."));
        s.On<HouseBurned>(e =>
        {
            ShowHouseBurned(e.Tile, e.Tick);
            feed.Add(e.Deaths > 0 ? $"A house burned down. {e.Deaths} died." : "A house burned down.", Palette.Warning);
        });
        s.On<RiotBroke>(e =>
        {
            _fx.FlashRed(0.35f);
            _camera.Shake(5, 0.3f * FxTimeScale);
            _villagers.Riot(_map.Centre(e.At ?? Sim.Layout.Plaza), TileSize * 4);
            var began = e.LeaderId is { } leader ? $" It began with {Name(leader)} and friends." : string.Empty;
            feed.Add((e.Deaths > 0 ? $"Riot! {e.Deaths} died in the streets." : "Riot in the streets!") + began, Palette.Warning);
        });
        s.On<DefianceSpread>(_ => feed.Add("Defiance spreads – nobody cares for your laws now.", Palette.Warning));
        s.On<ChaosThresholdCrossed>(e =>
        {
            if (e.Rising)
            {
                feed.Add($"Chaos rises past {e.Level:0}.", Palette.Warning);
            }
        });
        s.On<TownLost>(_ => feed.Add($"The town is lost. {Hud.NoLongerHeard} End it with THE RESET – or watch it tear itself apart.", Palette.Warning));
        s.On<RunEnded>(e =>
        {
            _emotes.Clear(); // nobody sleeps, sings or mourns in the empty valley
            if (e.Reason == RunEndReason.Extinction)
            {
                feed.Add("Nobody is left.", Palette.Warning);
            }
        });
        s.On<VerdictDelivered>(e =>
        {
            var path = ArchiveFolder is null ? null : RunArchive.Save(e.Summary, ArchiveFolder);
            LastArchivePath = path;
            GD.Print($"Run ended: {e.Verdict.Outcome} – {e.Verdict.Title}" + (path is null ? string.Empty : $" (saved {path})"));
            _verdict.Begin(e.Verdict, e.Summary, FxTimeScale);
        });
    }
}
