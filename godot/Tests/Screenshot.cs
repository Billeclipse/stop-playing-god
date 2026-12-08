using Godot;

namespace StopPlayingGod.Tests;

/// <summary>
/// Developer tool (needs a real display or Xvfb, not --headless): fast-forwards the main scene and saves a
/// screenshot. Usage: godot --path godot res://Tests/Screenshot.tscn -- --years 30 --out shot.png [--laws] [--verdict] [--hour 12] [--board] [--prayer] [--playtest]
/// [--people 400] [--size 1920x1080] [--zoom 3] [--fire | --rebuild] [--plaza] [--lawbreak]
/// (<c>--prayer</c> waits for the next prayer after those years, so the card and the petitioner's light are in the shot;
/// <c>--playtest</c> records a playtest log into user://playtests-screenshot, so REC and the end-of-run questions show;
/// <c>--people</c> waits for that population instead of the years; <c>--size</c> sets the window (borderless, at the
/// screen's corner); <c>--zoom</c> sets an integer art zoom centred on the town; <c>--fire</c> first finds, in a
/// separate headless run of seed 42 (deterministic, no commands), the hour three hours after the first fire (fires break
/// out at midnight, so this is a night shot), fast-forwards the game exactly there and frames the burning house at that
/// zoom; <c>--rebuild</c> does the same for the first daytime hour the building site on a burned plot is open. A fire
/// only happens in a full town, so the next site is always that rebuild: the two never share a frame (D91).
/// <c>--plaza</c> centres the zoom on the plaza; <c>--lawbreak</c> (with <c>--laws</c>) waits, an hour a frame in
/// daylight, for a villager who is on screen to break a law, centres on them with their red outline flash showing and
/// selects the adult nearest to them (D92).
/// </summary>
public sealed partial class Screenshot : Node
{
    private Main _main = null!;
    private int _years = 20;
    private string _out = "user://screenshot.png";
    private bool _board;
    private bool _verdict;
    private bool _laws;
    private bool _prayer;
    private bool _playtest;
    private int _settleFrames = -1;
    private int _hour = -1;
    private int _people;
    private int _zoom;
    private bool _fire;
    private bool _rebuild;
    private Vector2I _size;
    private (Spg.Core.Model.TilePos Tile, long Tick)? _burned;
    private long _fireTick = -1;
    private bool _plaza;
    private bool _lawbreak;
    private int? _breaker;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--years": _years = int.Parse(args[++i]); break;
                case "--out": _out = args[++i]; break;
                case "--verdict": _verdict = true; break;
                case "--laws": _laws = true; break;
                case "--hour": _hour = int.Parse(args[++i]); break;
                case "--board": _board = true; break;
                case "--prayer": _prayer = true; break;
                case "--playtest": _playtest = true; break;
                case "--people": _people = int.Parse(args[++i]); break;
                case "--zoom": _zoom = int.Parse(args[++i]); break;
                case "--fire": _fire = true; break;
                case "--rebuild": _rebuild = _fire = true; break;
                case "--plaza": _plaza = true; break;
                case "--lawbreak": _lawbreak = true; break;
                case "--size":
                    var wh = args[++i].Split('x');
                    _size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1]));
                    break;
            }
        }

        if (_size != Vector2I.Zero)
        {
            var window = GetWindow();
            window.Borderless = true;
            window.Position = DisplayServer.ScreenGetPosition();
            window.Size = _size;
            GD.Print($"Window {window.Size.X}x{window.Size.Y} on a {DisplayServer.ScreenGetSize().X}x{DisplayServer.ScreenGetSize().Y} screen");
        }

        _main = GD.Load<PackedScene>("res://Scenes/Main.tscn").Instantiate<Main>();
        _main.FixedSeed = 42;
        _main.PlaytestEnabled = _playtest; // screenshots are not playtests unless asked
        _main.PlaytestFolder = "user://playtests-screenshot";
        _main.TurboTicksPerFrame = 150;
        if (_fire)
        {
            _fireTick = FindMoment();
        }

        AddChild(_main);
        _main.Session.On<Spg.Core.Events.HouseBurned>(e => _burned = (e.Tile, e.Tick));
        _main.Session.On<Spg.Core.Events.LawBroken>(e => _breaker ??= e.VillagerId);
        if (_laws)
        {
            foreach (var law in _main.Sim.Config.Laws.Definitions)
            {
                _main.Sim.Enqueue(new Spg.Core.Commands.SetLawCommand(law.Id, true));
            }
        }
    }

    public override void _Process(double delta)
    {
        var sim = _main.Sim;
        if (_settleFrames < 0)
        {
            if (!_fire && (_people > 0 ? sim.State.Population < _people : sim.Clock.YearAt(sim.State.Tick) < _years))
            {
                return;
            }

            if (_fire && sim.State.Tick < _fireTick)
            {
                // Effects run in real seconds: while hours fly by, earlier fires would still blaze (and fill the fire
                // slots) at the moment of the shot. Keep them instant until the last hours before it.
                var left = _fireTick - sim.State.Tick;
                var calm = _rebuild || left > 4;
                _main.FxTimeScale = calm ? 0.001f : 1;
                _main.TurboTicksPerFrame = (int)Math.Min(150, calm && left > 4 ? left - 4 : left);
                return;
            }

            _main.FxTimeScale = 1;

            if (_fire && !IsMoment(sim))
            {
                throw new InvalidOperationException($"at tick {sim.State.Tick} the game does not show the fire and site the probe found");
            }

            if (_hour >= 0 && sim.Clock.HourOfDay(sim.State.Tick) != _hour)
            {
                _main.TurboTicksPerFrame = 1;
                return;
            }

            if (_lawbreak && !LawBreakerInSight(sim))
            {
                _main.TurboTicksPerFrame = 1;
                return;
            }

            if (_prayer && (sim.State.Demands.Count == 0 || (_hour >= 0 && sim.Clock.HourOfDay(sim.State.Tick) != _hour)) && !sim.State.TownLost)
            {
                _main.TurboTicksPerFrame = 1;
                return;
            }

            _main.TurboTicksPerFrame = 0;
            _main.SetSpeed(0);
            if (_lawbreak)
            {
                _main.Villagers.ClearLawFlashes();
            }

            int? adult = _prayer ? null : _lawbreak ? NearestAdult(sim, _breaker!.Value) : sim.State.Villagers.FirstOrDefault(v => v.Stage == Spg.Core.Model.LifeStage.Adult)?.Id;
            _main.Villagers.Select(adult);
            _main.Hud.Board.Expanded = _board;
            if (_verdict)
            {
                _main.FxTimeScale = 0.01f;
                _main.UseReset();
            }

            if (_zoom > 0)
            {
                var camera = _main.Camera;
                var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
                var at = _burned is { } fire && _fire ? map.HouseCentre(fire.Tile)
                    : _lawbreak ? _main.Villagers.PositionOf(_breaker!.Value)!.Value
                    : map.Centre(_plaza ? sim.Layout.Plaza : sim.Layout.Centre);
                camera.LookAt(at, _zoom / map.ArtScale);
            }

            _settleFrames = 90;
            return;
        }

        if (--_settleFrames > 0)
        {
            if (_settleFrames == 1 && _breaker is { } breaker && _lawbreak)
            {
                // The flash runs in real seconds and blinks; refresh it for the real law-breaker so the shot shows it lit.
                _main.Villagers.FlashLawBroken(breaker);
            }

            return;
        }

        var image = GetViewport().GetTexture().GetImage();
        var error = image.SavePng(_out);
        GD.Print($"Saved {_out}: {error} ({image.GetWidth()}x{image.GetHeight()}, year {sim.Clock.YearAt(sim.State.Tick)}, {sim.State.Population} people, " +
                 $"{sim.State.Houses.Count} houses, map viewport {_main.MapViewportSize.X}x{_main.MapViewportSize.Y} for a {_main.MapRect.Size.X}x{_main.MapRect.Size.Y} map at scale {_main.MapPixelScale:0.###}, " +
                 $"art zoom {_main.Camera.ArtZoom:0.###})");
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }

    /// <summary>Three hours into a fire (<c>--fire</c>), or a burned plot's rebuild site open by day (<c>--rebuild</c>).</summary>
    private bool IsMoment(Spg.Core.Simulation sim)
    {
        if (_burned is not { } fire)
        {
            return false;
        }

        var rebuilding = sim.State.Construction?.Tile == fire.Tile;
        return _rebuild
            ? rebuilding && sim.Clock.HourOfDay(sim.State.Tick) is >= 9 and <= 16
            : !rebuilding && sim.State.Tick - fire.Tick == 3;
    }

    /// <summary>The first tick (within 150 years) of the asked moment in a probe run of seed 42.</summary>
    private long FindMoment()
    {
        using var probe = new GameSession(Spg.Core.Config.ConfigLoader.LoadDefault(), 42);
        probe.On<Spg.Core.Events.HouseBurned>(e => _burned = (e.Tile, e.Tick));
        var sim = probe.Simulation;
        while (!sim.State.RunEnded && sim.State.Tick < sim.Clock.TicksPerYear * 150)
        {
            sim.Tick();
            if (IsMoment(sim))
            {
                GD.Print($"Probe: {(_rebuild ? "rebuilding" : "burning")} house at {_burned!.Value.Tile} (fire at tick {_burned.Value.Tick}), tick {sim.State.Tick}, year {sim.Clock.YearAt(sim.State.Tick)}");
                _burned = null;
                return sim.State.Tick;
            }
        }

        throw new InvalidOperationException($"seed 42 has no daytime {(_rebuild ? "rebuild" : "fire")} in {sim.Clock.YearAt(sim.State.Tick)} years");
    }

    /// <summary>The first law broken by daylight by someone drawn on the map (the earlier ones are forgotten).</summary>
    private bool LawBreakerInSight(Spg.Core.Simulation sim)
    {
        if (_breaker is not { } id)
        {
            return false;
        }

        if (sim.Clock.HourOfDay(sim.State.Tick) is >= 9 and <= 16 && _main.Villagers.IsDrawn(id))
        {
            return true;
        }

        _breaker = null;
        return false;
    }

    private int? NearestAdult(Spg.Core.Simulation sim, int near)
    {
        var at = _main.Villagers.PositionOf(near)!.Value;
        return sim.State.Villagers
            .Where(v => v.Id != near && v.Stage == Spg.Core.Model.LifeStage.Adult && _main.Villagers.IsDrawn(v.Id))
            .OrderBy(v => _main.Villagers.PositionOf(v.Id)!.Value.DistanceSquaredTo(at))
            .Select(v => (int?)v.Id)
            .FirstOrDefault();
    }
}
