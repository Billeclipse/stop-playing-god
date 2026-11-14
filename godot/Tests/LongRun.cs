using Godot;
using Spg.Core.Commands;
using Spg.Core.Model;

namespace StopPlayingGod.Tests;

/// <summary>
/// Long headless soak test: several in-game decades at max speed with all laws, regular Bless / Inspire / Smite,
/// a Reset with its Verdict, a second world, then a clean quit. tools/verify.sh fails on any "leaked", ERROR or
/// FATAL line in its output – this is what catches per-frame allocations and objects left alive at shutdown.
/// Run with <c>--fixed-fps 30</c> so each frame advances realistic game time (effects live as long as in play).
/// Usage: godot --headless --path godot --resolution 1280x720 --fixed-fps 30 res://Tests/LongRun.tscn [-- --ticks-per-frame 8]
/// </summary>
public sealed partial class LongRun : Node
{
    // 8 ticks per frame at --fixed-fps 30 is what reproduced the per-frame allocation leak (20k "leaked" lines and
    // an abort at quit) before it was fixed; much faster fast-forwarding hid it.
    private int _ticksPerFrame = 8;
    private const int FirstWorldYears = 30;
    private const int SecondWorldYears = 20;
    private const int TimeoutFrames = 200_000;

    private Main _main = null!;
    private int _frame;
    private int _world = 1;
    private bool _waitingForVerdict;
    private bool _done;

    public override void _Ready()
    {
        _main = GD.Load<PackedScene>("res://Scenes/Main.tscn").Instantiate<Main>();
        _main.FixedSeed = 7;
        var args = OS.GetCmdlineUserArgs();
        var i = Array.IndexOf(args, "--ticks-per-frame");
        if (i >= 0 && i + 1 < args.Length)
        {
            _ticksPerFrame = int.Parse(args[i + 1]);
        }

        _main.TurboTicksPerFrame = _ticksPerFrame;
        _main.FxTimeScale = 0.02f;
        AddChild(_main);
        EnableAllLaws();
    }

    public override void _Process(double delta)
    {
        if (_done)
        {
            return;
        }

        _frame++;
        if (_frame > TimeoutFrames)
        {
            Finish(1, $"LONG RUN FAILED: timed out in world {_world} at year {Year()}");
            return;
        }

        var sim = _main.Sim;
        if (_waitingForVerdict)
        {
            if (_main.IsShowingVerdict)
            {
                GD.Print($"[long] world {_world} judged: {_main.Verdict.Current?.Title}");
                _waitingForVerdict = false;
                _world = 2;
                _main.StartNewRun(8);
                EnableAllLaws();
            }

            return;
        }

        if (_frame % 40 == 0)
        {
            _main.UseBless();
        }

        if (_frame % 70 == 0)
        {
            _main.UseInspire();
        }

        if (_frame % 50 == 0 && sim.State.Villagers.Count > 3)
        {
            var target = sim.State.Villagers.OrderByDescending(v => v.LastLawBrokenTick ?? -1).First();
            _main.Villagers.Select(target.Id);
            _main.UseSmite();
        }

        if (_world == 1 && Year() >= FirstWorldYears)
        {
            GD.Print($"[long] world 1 after {Year()} years: population {sim.State.Population}, chaos {sim.State.Chaos:0}; THE RESET");
            _main.UseReset();
            _waitingForVerdict = true;
        }
        else if (_world == 2 && Year() >= SecondWorldYears)
        {
            GD.Print($"[long] world 2 after {Year()} years: population {sim.State.Population}, chaos {sim.State.Chaos:0}");
            Finish(0, "LONG RUN PASSED");
        }
    }

    private int Year() => _main.Sim.Clock.YearAt(_main.Sim.State.Tick);

    private void EnableAllLaws()
    {
        foreach (var law in _main.Sim.Config.Laws.Definitions)
        {
            _main.Sim.Enqueue(new SetLawCommand(law.Id, true));
        }
    }

    private void Finish(int code, string message)
    {
        _done = true;
        if (code == 0)
        {
            GD.Print(message);
        }
        else
        {
            GD.PrintErr(message);
        }

        GetTree().Quit(code);
    }
}
