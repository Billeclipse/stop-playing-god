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
    private const int MaxTicksPerFrame = 64;
    private const float WorldMargin = 10;

    private readonly GameConfig _config = ConfigLoader.LoadDefault();
    private Node2D _world = null!;
    private TownView _town = null!;
    private VillagersLayer _villagers = null!;
    private Hud _hud = null!;
    private ScreenFx _fx = null!;
    private VerdictScreen _verdict = null!;
    private double _tickAccumulator;
    private int _speedBeforePause = 1;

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

    public int Speed { get; private set; } = 1;

    public GameSession Session { get; private set; } = null!;

    public Simulation Sim => Session.Simulation;

    public bool IsShowingVerdict => _verdict.Showing;

    public VerdictScreen Verdict => _verdict;

    public VillagersLayer Villagers => _villagers;

    public override void _Ready()
    {
        _world = new Node2D { Name = "World", Position = new Vector2(WorldMargin, Hud.TopBarHeight + WorldMargin) };
        AddChild(_world);
        _town = new TownView { Name = "TownView" };
        _villagers = new VillagersLayer { Name = "Villagers" };
        _world.AddChild(_town);
        _world.AddChild(_villagers);

        _hud = new Hud { Name = "Hud", Config = _config };
        AddChild(_hud);
        _fx = new ScreenFx { Name = "ScreenFx" };
        AddChild(_fx);
        _fx.SetShakeTarget(_world);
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
        var map = new TileMapping(ComputeTileSize());
        _town.Bind(Sim, map);
        _villagers.Reset(map);
        _villagers.Sync(Sim);
        _hud.Feed.Clear();
        _hud.Feed.Add($"A new world (seed {actualSeed}). Two people, one house.", Palette.Ambiguous);
        _verdict.HideVerdict();
        _tickAccumulator = 0;
        SubscribeVisuals();
        GD.Print($"New world, seed {actualSeed}");
    }

    public void SetSpeed(int speed)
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
        if (!sim.State.RunEnded)
        {
            var ticks = 0;
            if (TurboTicksPerFrame > 0)
            {
                ticks = TurboTicksPerFrame;
            }
            else if (Speed > 0)
            {
                var perSecond = TicksPerSecondAt1x > 0 ? TicksPerSecondAt1x : _config.Targets.TicksPerSecondAt1x;
                _tickAccumulator += delta * perSecond * Speed;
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
            }
        }

        _hud.Refresh(sim, Speed, sim.Context.FindVillager(_villagers.SelectedId));
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_verdict.Showing)
        {
            return;
        }

        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            _villagers.SelectAt(_villagers.GetLocalMousePosition());
            GetViewport().SetInputAsHandled();
            return;
        }

        if (@event is InputEventKey { Pressed: true, Echo: false } key)
        {
            switch (key.Keycode)
            {
                case Key.Space: TogglePause(); break;
                case Key.Key1: SetSpeed(1); break;
                case Key.Key2: SetSpeed(2); break;
                case Key.Key3: SetSpeed(4); break;
                case Key.B: UseBless(); break;
                case Key.S: UseSmite(); break;
                case Key.I: UseInspire(); break;
                case Key.Escape: _villagers.Select(null); break;
                default: return;
            }

            GetViewport().SetInputAsHandled();
        }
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

    private float ComputeTileSize()
    {
        var viewport = GetViewportRect().Size;
        var width = viewport.X - Hud.SidePanelWidth - (3 * WorldMargin);
        var height = viewport.Y - Hud.TopBarHeight - (2 * WorldMargin);
        var size = Mathf.Min(width / Sim.Layout.Width, height / Sim.Layout.Height);
        return Mathf.Max(8, Mathf.Floor(size));
    }

    private void SubscribeVisuals()
    {
        var s = Session;
        var feed = _hud.Feed;
        string Name(int id) => Sim.Context.FindVillager(id)?.FullName ?? "someone";

        s.On<LawBroken>(e => _villagers.Dot(e.VillagerId)?.FlashLawBroken());
        s.On<VillagerSmitten>(e =>
        {
            _fx.Shake(10, 0.4f * FxTimeScale);
            _fx.FlashRed(0.18f);
            feed.Add($"You smote {e.Name}.", Palette.Warning);
        });
        s.On<BlessingGiven>(e => feed.Add($"You blessed the land: +{e.Food:0} food, {e.VillagersTouched} rejoiced.", Palette.Good));
        s.On<InspirationGiven>(e => feed.Add($"You inspired {e.VillagersTouched} villagers.", Palette.Good));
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
            feed.Add(e.Deaths > 0 ? $"A house burned down. {e.Deaths} died." : "A house burned down.", Palette.Warning);
        });
        s.On<RiotBroke>(e =>
        {
            _fx.FlashRed(0.35f);
            _fx.Shake(5, 0.3f * FxTimeScale);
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
