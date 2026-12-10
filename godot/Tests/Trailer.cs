using System.Globalization;
using Godot;
using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;

namespace StopPlayingGod.Tests;

/// <summary>
/// Developer tool (D96), like Screenshot.tscn: a scripted god run for the showcase trailer, recorded with Godot's Movie
/// Maker. <see cref="TrailerPlanner"/> first runs the seed headless to find the nine beats and the commands that make
/// them; this node then plays the real game with those commands queued at exactly the same ticks (so the recording is
/// the run that was planned, and it checks that it is), driving the speed, a scripted camera and fades through black
/// between beats. It prints one <c>TRAILER BEAT</c> line per beat with its frame range, which
/// <c>tools/trailer/make_media.py</c> cuts the clips by. Changes nothing in Core or in the game's scripts.
/// Record: godot --path godot --resolution 1920x1080 --fixed-fps 60 --write-movie out.avi res://Tests/Trailer.tscn
///   -- --no-playtest-log --no-archive [--seed 13] [--growth-years 38] [--only 7] [--hold 3] [--pace 0.5]
/// (--hold stretches every hold, --pace slows every shot: the GIF is beat 7 alone, held longer and slower)
/// Plan only (headless, no movie): ... res://Tests/Trailer.tscn -- --plan-only [--seeds 1-40]
/// </summary>
public sealed partial class Trailer : Node
{
    public const long DefaultSeed = 13;
    private const int Fade = 12;
    private const int Move = 72;
    private const int MaxJump = 400;

    private readonly List<string> _beats = new();
    private readonly List<string> _problems = new();
    private GameConfig _config = null!;
    private Main _main = null!;
    private TrailerPlan _plan = null!;
    private TrailerCamera _camera = null!;
    private ColorRect _black = null!;
    private IEnumerator<bool> _script = null!;
    private long _seed = DefaultSeed;
    private int _growthYears = 38;
    private int _only;
    private float _hold = 1;
    private int _frame;
    private int _turbo;
    private double _pace = 1;
    private double _paceScale = 1;
    private int _holdStart;
    private int _holdEnd;
    private int _flashesFrom;
    private CanvasLayer _screenFx = null!;
    private int _nextCue;
    private int _beatStart;
    private bool _breakSeen;
    private bool _fireSeen;
    private bool _smiteSeen;

    private Spg.Core.Simulation Sim => _main.Sim;

    private long Tick => Sim.State.Tick;

    public override void _Ready()
    {
        _config = ConfigLoader.LoadDefault();
        var args = OS.GetCmdlineUserArgs();
        string? seeds = null;
        var planOnly = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--seed": _seed = long.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--seeds": seeds = args[++i]; break;
                case "--growth-years": _growthYears = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--only": _only = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--hold": _hold = float.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--pace": _paceScale = double.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--plan-only": planOnly = true; break;
            }
        }

        if (planOnly)
        {
            PlanSeeds(seeds);
            return;
        }

        _plan = new TrailerPlanner(_config, _seed, _growthYears).Plan();
        GD.Seed(1); // the camera shake uses Godot's global random: the same shake every recording
        _main = GD.Load<PackedScene>("res://Scenes/Main.tscn").Instantiate<Main>();
        _main.FixedSeed = _seed;
        _main.PlaytestEnabled = false;
        _main.ArchiveFolder = null; // a recording never writes into the player's user://runs (D94)
        _main.MouseEnabled = false; // a cursor resting on the window must not hover, slow time or click (D96)
        GetViewport().GuiDisableInput = true; // nor light buttons or open HUD tooltips; card answers are pressed in code
        AddChild(_main);
        GD.Print(_plan.Describe(Sim.Clock));
        GD.Print($"TRAILER window {GetWindow().Size.X}x{GetWindow().Size.Y}");
        _screenFx = _main.GetNode<CanvasLayer>("ScreenFx");
        _camera = new TrailerCamera(_main.Camera, new TileMapping(Main.TileSize, _main.Catalog.TilePixels).ArtScale);
        var layer = new CanvasLayer { Layer = 120 };
        _black = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
        _black.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(_black);
        AddChild(layer);
        _main.Session.On<LawBroken>(e => _breakSeen |= e.VillagerId == _plan.Breaker);
        _main.Session.On<HouseBurned>(e => _fireSeen |= e.Tile == _plan.FireTile);
        _main.Session.On<VillagerSmitten>(e => _smiteSeen |= e.VillagerId == _plan.SmiteTarget && _main.Villagers.IsDrawn(e.VillagerId));
        _script = Script().GetEnumerator();
    }

    public override void _Process(double delta)
    {
        if (_main is null)
        {
            return;
        }

        _turbo = 0;
        if (!_script.MoveNext())
        {
            Finish();
            return;
        }

        _camera.Update();
        QueueCues();
        _screenFx.Visible = _turbo == 0 && _frame >= _flashesFrom;
        if (_turbo > 0)
        {
            _flashesFrom = _frame + 30; // a fast-forward's riots and fires flash in real seconds: keep them off the next shot
        }

        _frame++;
    }

    private void Finish()
    {
        foreach (var beat in _beats)
        {
            GD.Print(beat);
        }

        GD.Print($"TRAILER frames {_frame}, drawn {Engine.GetFramesDrawn()}, tick {Tick}, year {Sim.Clock.YearAt(Tick)}");
        foreach (var problem in _problems)
        {
            GD.PrintErr($"TRAILER MISMATCH: {problem}");
        }

        GD.Print(_problems.Count == 0 ? "TRAILER DONE" : "TRAILER FAILED");
        SetProcess(false);
        GetTree().Quit(_problems.Count == 0 ? 0 : 1);
    }

    /// <summary>
    /// Queues the plan's commands whose tick is now (before Main ticks this frame) and keeps a fast-forward from
    /// jumping past the next one. Outside fast-forwards the speeds used stay ≤ 1 tick a frame, so every tick is seen.
    /// </summary>
    private void QueueCues()
    {
        var cues = _plan.Cues;
        while (_nextCue < cues.Count && cues[_nextCue].Tick <= Tick)
        {
            var cue = cues[_nextCue++];
            if (cue.Tick != Tick)
            {
                _problems.Add($"cue '{cue.Note}' for tick {cue.Tick} came at tick {Tick}");
            }

            Give(cue.Command);
        }

        if (_turbo > 0 && _nextCue < cues.Count)
        {
            _turbo = (int)Math.Min(_turbo, cues[_nextCue].Tick - Tick);
        }

        _main.TurboTicksPerFrame = Math.Max(0, _turbo);
    }

    /// <summary>Card answers are pressed on their card and THE RESET goes through Main, as a player would; the rest is queued.</summary>
    private void Give(Spg.Core.ICommand command)
    {
        switch (command)
        {
            case AnswerDemandCommand answer when _main.Hud.Rail.SlotOf(answer.DemandId) is var slot and >= 0 && _main.Speed > 0:
                _main.Hud.Rail.PressOption(slot, answer.OptionId);
                break;
            case ResetCommand when _main.Speed > 0:
                _main.UseReset();
                break;
            default:
                Sim.Enqueue(command);
                break;
        }
    }

    private IEnumerable<bool> Script()
    {
        var beats = new Func<IEnumerable<bool>>[] { FirstTwo, Growth, Law, Cards, Powers, Crowding, NightFire, RiotAndLost, Verdict };
        string[] names = ["first-two", "growth", "law", "cards", "powers", "crowding", "night-fire", "riot-lost", "verdict"];
        for (var i = 0; i < beats.Length; i++)
        {
            if (_only > 0 && i + 1 != _only)
            {
                continue;
            }

            _beatStart = -1;
            foreach (var step in beats[i]())
            {
                yield return step;
            }

            _beats.Add($"TRAILER BEAT {i + 1:00} {names[i]} {_beatStart} {_frame} ({(_frame - _beatStart) / 60.0:0.0} s)");
            GD.Print(_beats[^1]);
            if (_holdEnd > _holdStart)
            {
                _beats.Add($"TRAILER HOLD {i + 1:00} {_holdStart} {_holdEnd}");
                GD.Print(_beats[^1]);
                _holdStart = _holdEnd = 0;
            }
            if (_only > 0)
            {
                yield break;
            }
        }
    }

    // ---- the nine beats -------------------------------------------------------------------------------------------

    /// <summary>1: the empty valley at dawn, then close on the First Two.</summary>
    private IEnumerable<bool> FirstTwo()
    {
        var first = Sim.State.Villagers[0].Id;
        var second = Sim.State.Villagers[1].Id;
        Pace(0.25);
        foreach (var f in Cut(_plan.FirstMorning)) yield return f;
        foreach (var f in Frames(Hold(50))) yield return f;
        _camera.MoveTo(() => Midpoint(first, second), 3, 90);
        foreach (var f in Frames(90 + Hold(200))) yield return f;
        _camera.Fit(Move);
        foreach (var f in Frames(Move)) yield return f;
        foreach (var f in FadeOut()) yield return f;
    }

    /// <summary>2: a year of seasons at Fastest, then the town grows a year per step (always autumn, 14:00).</summary>
    private IEnumerable<bool> Growth()
    {
        Pace(4);
        foreach (var f in Cut(_plan.SeasonsFrom)) yield return f;
        foreach (var f in Until(_plan.SeasonsTo)) yield return f;
        var year = Sim.Clock.TicksPerYear;
        for (var at = ((_plan.SeasonsTo / year) + 1) * year + TrailerPlanner.GrowthHourOfYear; at <= _plan.GrowthTo; at += year)
        {
            Pace(Frozen);
            foreach (var f in Jump(at)) yield return f;
            foreach (var f in Frames(4)) yield return f;
        }

        foreach (var f in Frames(Hold(40))) yield return f;
        foreach (var f in FadeOut()) yield return f;
    }

    /// <summary>3: a law is decreed (top bar, feed); the first to break it flashes red with a "!".</summary>
    private IEnumerable<bool> Law()
    {
        Pace(0.3);
        foreach (var f in Cut(_plan.DecreeTick - 1)) yield return f;
        foreach (var f in Until(_plan.DecreeTick + 1)) yield return f;
        foreach (var f in Frames(Hold(60))) yield return f;
        if (_plan.BreakTick - 3 > Tick + 1)
        {
            foreach (var f in FadeOut()) yield return f;
            foreach (var f in Cut(_plan.BreakTick - 3)) yield return f;
        }

        _camera.MoveTo(() => Position(_plan.Breaker), 3, (int)Math.Max(30, (_plan.BreakTick - Tick) * 60 / (_config.Targets.TicksPerSecondAt1x * _pace)));
        foreach (var f in Until(_plan.BreakTick)) yield return f;
        Check(_breakSeen, $"villager {_plan.Breaker} did not break {_plan.Law} at tick {_plan.BreakTick}");
        foreach (var f in Frames(Hold(170))) yield return f;
        _camera.Fit(Move);
        foreach (var f in Frames(Move)) yield return f;
        foreach (var f in FadeOut()) yield return f;
    }

    /// <summary>4: the cards – a prayer granted, the accused pardoned, strangers welcomed (one shot, or one per morning).</summary>
    private IEnumerable<bool> Cards()
    {
        var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
        foreach (var shot in _plan.CardShots)
        {
            Pace(0.25);
            _camera.Fit(0);
            foreach (var f in Cut(shot.Start)) yield return f;
            foreach (var f in Frames(Hold(30))) yield return f;
            _camera.MoveTo(() => shot.Subject is { } id ? Position(id) : map.Centre(Sim.Layout.Plaza), 3, Move);
            foreach (var t in shot.Answers)
            {
                foreach (var f in Until(t + 1)) yield return f;
            }

            foreach (var f in Frames(Hold(90))) yield return f;
            _camera.Fit(Move);
            foreach (var f in Frames(Move)) yield return f;
            foreach (var f in FadeOut()) yield return f;
        }

        Check(Sim.State.Demands.Open.Count(d => _plan.Cues.Any(c => c.Command is AnswerDemandCommand a && a.DemandId == d.Id)) == 0, "a card stayed open after its answer");
    }

    /// <summary>5: Bless (sparkles over the plaza), Inspire (a beam), then Smite (a bolt, in slow motion).</summary>
    private IEnumerable<bool> Powers()
    {
        var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
        var plaza = map.Centre(Sim.Layout.Plaza);
        Pace(0.35);
        foreach (var f in Cut(_plan.BlessTick - 3)) yield return f;
        _camera.MoveTo(() => plaza, 3, Move);
        foreach (var f in Until(_plan.SmiteTick - 1)) yield return f;
        _main.Villagers.Select(_plan.SmiteTarget);
        foreach (var f in Until(_plan.SmiteTick)) yield return f;
        Pace(0.15);
        foreach (var f in Until(_plan.SmiteTick + 1)) yield return f;
        Check(_smiteSeen, $"villager {_plan.SmiteTarget} was not smitten in sight at tick {_plan.SmiteTick}");
        foreach (var f in Frames(Hold(140))) yield return f;
        _main.Villagers.Select(null);
        Pace(0.35);
        _camera.Fit(Move);
        foreach (var f in Frames(Move)) yield return f;
        foreach (var f in FadeOut()) yield return f;
    }

    /// <summary>6: the morning after a riot – red house counts, the plaza's "+N", hungry and angry balloons.</summary>
    private IEnumerable<bool> Crowding()
    {
        var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
        Pace(0.2);
        foreach (var f in Cut(_plan.CrowdTick)) yield return f;
        foreach (var f in Frames(Hold(30))) yield return f;
        _camera.MoveTo(() => map.Centre(Sim.Layout.Plaza), 3, Move);
        foreach (var f in Frames(Move + Hold(200))) yield return f;
        _camera.Fit(Move);
        foreach (var f in Frames(Move)) yield return f;
        foreach (var f in FadeOut()) yield return f;
    }

    /// <summary>7: night – lit windows, then a house catches fire at midnight and smokes.</summary>
    private IEnumerable<bool> NightFire()
    {
        var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
        Pace(0.2);
        foreach (var f in Cut(_plan.FireTick - 4)) yield return f;
        _camera.MoveTo(() => map.HouseCentre(_plan.FireTile), 3, Move + 30);
        foreach (var f in Until(_plan.FireTick)) yield return f;
        Check(_fireSeen, $"the house at {_plan.FireTile} did not burn at tick {_plan.FireTick}");
        foreach (var f in Held(Hold(200))) yield return f;
        _camera.Fit(Move);
        foreach (var f in Frames(Move)) yield return f;
        foreach (var f in FadeOut()) yield return f;
    }

    /// <summary>8: a riot with torches, and the town turning grey – TOWN LOST (in Core's order).</summary>
    private IEnumerable<bool> RiotAndLost()
    {
        if (_plan.RiotTick <= _plan.LostTick)
        {
            foreach (var f in Riot()) yield return f;
            foreach (var f in Lost()) yield return f;
        }
        else
        {
            foreach (var f in Lost()) yield return f;
            foreach (var f in Riot()) yield return f;
        }
    }

    private IEnumerable<bool> Riot()
    {
        var map = new TileMapping(Main.TileSize, _main.Catalog.TilePixels);
        Pace(0.25);
        foreach (var f in Cut(_plan.RiotTick - 1)) yield return f;
        _camera.MoveTo(() => map.Centre(Sim.Layout.Plaza), 3, Move);
        foreach (var f in Frames(Move)) yield return f;
        while (_main.Fx.Torches < 2 && Tick < _plan.RiotTick + 8)
        {
            yield return true;
        }

        Check(_main.Fx.Torches >= 2, "no torches in the riot");
        foreach (var f in Frames(Hold(200))) yield return f;
        foreach (var f in FadeOut()) yield return f;
    }

    private IEnumerable<bool> Lost()
    {
        Pace(0.5);
        _camera.Fit(0);
        foreach (var f in Cut(_plan.LostTick - 3)) yield return f;
        foreach (var f in Until(_plan.LostTick)) yield return f;
        Check(Sim.State.IsLost, $"the town was not lost at tick {_plan.LostTick}");
        foreach (var f in Frames(Hold(200))) yield return f;
        foreach (var f in FadeOut()) yield return f;
    }

    /// <summary>9: THE RESET – the white fade – and the Verdict with its title.</summary>
    private IEnumerable<bool> Verdict()
    {
        Pace(1);
        _camera.Fit(0);
        foreach (var f in Cut(_plan.ResetTick - 3)) yield return f;
        while (!_main.IsShowingVerdict)
        {
            yield return true;
        }

        foreach (var f in Frames(Hold(240))) yield return f;
        foreach (var f in FadeOut()) yield return f;
    }

    // ---- building blocks --------------------------------------------------------------------------------------------

    /// <summary>A speed slow enough that no tick comes in the few frames it is used (time stands still without "paused").</summary>
    private const double Frozen = 0.001;

    private int Hold(int frames) => (int)(frames * _hold);

    /// <summary>
    /// Runs time at <paramref name="speed"/> × normal while the top bar shows the nearest of the player's own speeds at or
    /// below it (¾×, 1×, 2×, 4×): slow motion goes through Main's public hours-per-second, not an odd speed the HUD would
    /// show as paused. The walkers' pace follows, so they don't hurry ahead of the clock.
    /// </summary>
    private void Pace(double speed)
    {
        _pace = speed;
        speed = speed == Frozen ? speed : speed * _paceScale;
        var shown = speed >= 4 ? 4 : speed >= 2 ? 2 : speed >= 1 ? 1 : 0.75;
        var hours = _config.Targets.TicksPerSecondAt1x * speed / shown;
        _main.TicksPerSecondAt1x = hours;
        _main.Villagers.HoursPerSecondAt1x = (float)hours;
        _main.SetSpeed(shown);
    }

    /// <summary>Under black: fast-forward to <paramref name="tick"/> (the plan's commands are queued on the way), then fade in.</summary>
    private IEnumerable<bool> Cut(long tick)
    {
        _black.Color = Colors.Black;
        var pace = _pace;
        Pace(Frozen);
        foreach (var f in Jump(tick)) yield return f;
        Pace(pace);
        if (_beatStart < 0)
        {
            _beatStart = _frame; // a beat's clip starts at its first fade-in, after the jump under black
        }
        for (var i = 1; i <= Fade; i++)
        {
            _black.Color = new Color(0, 0, 0, 1 - (i / (float)Fade));
            yield return true;
        }
    }

    private IEnumerable<bool> FadeOut()
    {
        for (var i = 1; i <= Fade; i++)
        {
            _black.Color = new Color(0, 0, 0, i / (float)Fade);
            yield return true;
        }
    }

    /// <summary>Fast-forward (several ticks a frame) until Core's tick is <paramref name="tick"/>.</summary>
    private IEnumerable<bool> Jump(long tick)
    {
        while (Tick < tick && !Sim.State.RunEnded)
        {
            _turbo = (int)Math.Min(MaxJump, tick - Tick);
            yield return true;
        }
    }

    /// <summary>Plays at the current speed until Core's tick is <paramref name="tick"/>.</summary>
    private IEnumerable<bool> Until(long tick)
    {
        while (Tick < tick && !Sim.State.RunEnded)
        {
            yield return true;
        }
    }

    /// <summary>A still hold whose frames the beat's <c>TRAILER HOLD</c> line reports (the GIF is cut from it).</summary>
    private IEnumerable<bool> Held(int count)
    {
        _holdStart = _frame;
        foreach (var f in Frames(count))
        {
            yield return f;
        }

        _holdEnd = _frame;
    }

    private static IEnumerable<bool> Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            yield return true;
        }
    }

    private Vector2 Position(int id) => _main.Villagers.PositionOf(id) ?? _main.Camera.Position;

    private Vector2 Midpoint(int a, int b) => (Position(a) + Position(b)) / 2;

    private void Check(bool condition, string problem)
    {
        if (!condition)
        {
            _problems.Add(problem);
        }
    }

    /// <summary><c>--plan-only</c>: plans each seed headless and says which beats it misses.</summary>
    private void PlanSeeds(string? range)
    {
        var (from, to) = (_seed, _seed);
        if (range is not null)
        {
            var parts = range.Split('-');
            from = long.Parse(parts[0], CultureInfo.InvariantCulture);
            to = long.Parse(parts[^1], CultureInfo.InvariantCulture);
        }

        for (var seed = from; seed <= to; seed++)
        {
            try
            {
                var plan = new TrailerPlanner(_config, seed, _growthYears).Plan();
                var clock = new Spg.Core.Time.GameClock(_config.Time);
                GD.Print(range is null ? plan.Describe(clock) : $"seed {seed}: OK – law {plan.Law}, cards {plan.CardShots.Count} shot(s) from year {clock.YearAt(plan.CardShots[0].Start)}, powers year {clock.YearAt(plan.BlessTick)}, crowd year {clock.YearAt(plan.CrowdTick)}, fire year {clock.YearAt(plan.FireTick)}, riot {plan.RiotTick}, lost {plan.LostTick} (year {clock.YearAt(plan.LostTick)}), break after {plan.BreakTick - plan.DecreeTick} h");
            }
            catch (InvalidOperationException e)
            {
                GD.Print($"seed {seed}: no – {e.Message}");
            }
        }

        GetTree().Quit();
    }
}
