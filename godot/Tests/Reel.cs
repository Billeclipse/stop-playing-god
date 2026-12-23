using System.Globalization;
using Godot;
using Spg.Core.Model;

namespace StopPlayingGod.Tests;

/// <summary>
/// Records what the game feels like (F1): skips the real game (seed 42) to a year, then plays it for a while and prints how
/// fast people moved – the share of the walking time and of all outdoor time above <see cref="FastTilesPerSecond"/>. With
/// Godot's <c>--write-movie</c> it is also a clip (cut the skipped years off at the printed start frame); headless it only
/// measures. Usage: godot --path godot --fixed-fps 30 [--write-movie x.avi] res://Tests/Reel.tscn -- [--year 20] [--speed 1]
/// [--seconds 20] [--laws] [--seed 42] [--far] [--moment strangers|away|decree|ending]: from that year on it waits for a strangers card and welcomes
/// them or turns them away, decrees Rest Day, or resets the town and shows the Verdict (every card before was answered with its first option).
/// </summary>
public sealed partial class Reel : Node
{
    private const float FastTilesPerSecond = 5;
    private const double SettleSeconds = 2;
    private const double MomentSeconds = 4;

    private readonly Dictionary<int, Vector2> _last = new();
    private int _year = 20;
    private double _speed = 1;
    private double _seconds = 20;
    private bool _laws;
    private int _seed = 42;
    private string _moment = string.Empty;
    private bool _far;
    private bool _raided;
    private bool _done;
    private Main _main = null!;
    private double _elapsed = -1;
    private int _frame;
    private bool _started;
    private double _outdoors;
    private double _walking;
    private double _fast;
    private float _top;
    private bool _slowed;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--year": _year = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--speed": _speed = double.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--seconds": _seconds = double.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--laws": _laws = true; break;
                case "--seed": _seed = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--far": _far = true; break;
                case "--moment": _moment = args[++i]; break;
            }
        }

        _main = GD.Load<PackedScene>("res://Scenes/Main.tscn").Instantiate<Main>();
        _main.FixedSeed = _seed;
        _main.PlaytestEnabled = false;
        _main.ArchiveFolder = null;
        _main.TurboTicksPerFrame = 24;
        AddChild(_main);
        foreach (var law in _laws ? _main.Sim.Config.Laws.Definitions : [])
        {
            _main.Sim.Enqueue(new Spg.Core.Commands.SetLawCommand(law.Id, true));
        }
    }

    public override void _Process(double delta)
    {
        _frame++;
        var sim = _main.Sim;
        if (_elapsed < 0)
        {
            var early = sim.Clock.YearAt(sim.State.Tick) < _year;
            if (early || (_moment is "strangers" or "away" && !sim.State.Demands.Any<Strangers>(_ => true)))
            {
                if (_moment == "ending" || !early)
                {
                    Answer(sim);
                }

                return;
            }

            _main.TurboTicksPerFrame = 0;
            _main.SetSpeed(_speed);
            if (_far)
            {
                _main.Camera.LookAt(_main.Town.Valley.GetCenter(), 0);
            }

            _elapsed = 0;
            return;
        }

        _elapsed += delta;
        if (_elapsed < SettleSeconds)
        {
            return;
        }

        if (!_started)
        {
            _started = true;
            GD.Print($"REEL START frame {_frame}: year {sim.Clock.YearAt(sim.State.Tick)}, {sim.State.Population} people");
        }

        if (!_done && _elapsed >= SettleSeconds + MomentSeconds)
        {
            _done = true;
            if (_moment is "strangers" or "away")
            {
                Answer(sim, _moment == "away" ? 1 : 0);
            }
            else if (_moment == "decree")
            {
                sim.Enqueue(new Spg.Core.Commands.SetLawCommand(Spg.Core.Laws.RestDayLaw.Key, true));
            }
            else if (_moment == "ending")
            {
                _main.UseReset();
            }
        }

        if (_moment == "away" && !_raided && _elapsed >= SettleSeconds + (2.5 * MomentSeconds))
        {
            _raided = true; // the real raid comes years later; the clip shows how it looks
            sim.Context.Publish(new Spg.Core.Events.EchoFired(sim.State.Tick, ScheduledEcho.Raid, null, string.Empty));
        }

        _slowed |= _main.EffectiveSpeed != _main.Speed;
        Measure((float)delta);
        if (_elapsed >= SettleSeconds + _seconds)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"REEL year {_year} speed {_speed}x laws {_laws}: {sim.State.Population} people; above {FastTilesPerSecond} tiles/s: {_fast / Math.Max(1e-9, _walking):P2} of walking time, {_fast / Math.Max(1e-9, _outdoors):P2} of outdoor time; walking {_walking / Math.Max(1e-9, _outdoors):P1} of it; top {_top:0.0} tiles/s{(_slowed ? "; SLOWED BY THE MOUSE" : string.Empty)}"));
            GetTree().Quit();
        }
    }

    /// <summary>Every open card gets its first option (welcome, punish, grant…) or another.</summary>
    private static void Answer(Spg.Core.Simulation sim, int option = 0)
    {
        foreach (var demand in sim.State.Demands.Open)
        {
            sim.Enqueue(new Spg.Core.Commands.AnswerDemandCommand(demand.Id, demand.Options[Math.Min(option, demand.Options.Count - 1)].Id));
        }
    }

    private void Measure(float delta)
    {
        foreach (var w in _main.Villagers.All)
        {
            if (_last.TryGetValue(w.Id, out var from) && !w.Indoors)
            {
                var speed = from.DistanceTo(w.Position) / Main.TileSize / delta;
                _outdoors += delta;
                _walking += speed > 0.01f ? delta : 0;
                _fast += speed > FastTilesPerSecond + 0.01f ? delta : 0;
                _top = Math.Max(_top, speed);
            }

            _last[w.Id] = w.Position;
        }
    }
}
