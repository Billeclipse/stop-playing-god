using Godot;
using Spg.Core.Commands;
using Spg.Core.Model;

namespace StopPlayingGod.Tests;

/// <summary>
/// Long headless soak test: several in-game decades at max speed with all laws, regular Bless / Inspire / Smite,
/// a Reset with its Verdict, a second world judged the same way, a third world quit midway, then a clean quit. The
/// playtest log records all three into its own folder: three logs (reset, reset, quit) must parse. tools/verify.sh
/// fails on any "leaked", ERROR or FATAL line in its output – this is what catches per-frame allocations and objects left alive at shutdown.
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
    private const int ThirdWorldYears = 3;
    private const string PlaytestFolder = "user://playtests-longrun";
    private const int TimeoutFrames = 200_000;

    private Main _main = null!;
    private int _frame;
    private int _world = 1;
    private int _fxPeak;
    private int _burstPeak;
    private int _torchPeak;
    private int _emotePeak;
    private int _shownPeak;
    private bool _lostSeen;
    private bool _waitingForVerdict;
    private bool _done;

    public override void _Ready()
    {
        _main = GD.Load<PackedScene>("res://Scenes/Main.tscn").Instantiate<Main>();
        _main.FixedSeed = 7;
        _main.PlaytestEnabled = true;
        _main.PlaytestFolder = PlaytestFolder;
        _main.ArchiveFolder = null; // a test run never writes into the player's user://runs (D94)
        ClearPlaytestFolder();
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

        if (!TrackPools())
        {
            return;
        }

        var sim = _main.Sim;
        if (_waitingForVerdict)
        {
            if (_main.IsShowingVerdict)
            {
                GD.Print($"[long] world {_world} judged: {_main.Verdict.Current?.Title}");
                _waitingForVerdict = false;
                _world++;
                _main.StartNewRun(6 + _world);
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
            GD.Print($"[long] world 2 after {Year()} years: population {sim.State.Population}, chaos {sim.State.Chaos:0}; THE RESET");
            _main.UseReset();
            _waitingForVerdict = true;
        }
        else if (_world == 3 && Year() >= ThirdWorldYears)
        {
            GD.Print($"[long] world 3 after {Year()} years: quit midway");
            GD.Print($"[long] pools over all three worlds: particles peak {_fxPeak}/{_main.Fx.Capacity}, effect bursts {_burstPeak}, torches {_torchPeak}; emotes held peak {_emotePeak}/{EmoteLayer.PoolSize}, shown peak {_shownPeak}/{_main.Emotes.Budget}; lost-town look seen: {_lostSeen}");
            _main.Playtest.FinishAsQuit(); // what closing the window does
            var code = CheckPlaytestLogs();
            Finish(code, code == 0 ? "LONG RUN PASSED" : "LONG RUN FAILED: the playtest logs are not reset, reset, quit");
        }
    }

    /// <summary>Effect and emote pools stay within their fixed sizes every frame (D93); peaks are reported at the end.</summary>
    private bool TrackPools()
    {
        var fx = _main.Fx;
        var emotes = _main.Emotes;
        _fxPeak = Math.Max(_fxPeak, fx.ActiveParticles);
        _burstPeak = Math.Max(_burstPeak, fx.ActiveBursts);
        _torchPeak = Math.Max(_torchPeak, fx.Torches);
        _emotePeak = Math.Max(_emotePeak, emotes.Active);
        _shownPeak = Math.Max(_shownPeak, emotes.ShownCount);
        _lostSeen |= _main.LostLook.Active;
        if (fx.ActiveParticles <= fx.Capacity && emotes.Active <= EmoteLayer.PoolSize && emotes.ShownCount <= emotes.Budget)
        {
            return true;
        }

        Finish(1, $"LONG RUN FAILED: a pool overflowed ({fx.ActiveParticles}/{fx.Capacity} particles, {emotes.Active}/{EmoteLayer.PoolSize} emotes, {emotes.ShownCount}/{emotes.Budget} shown)");
        return false;
    }

    private int Year() => _main.Sim.Clock.YearAt(_main.Sim.State.Tick);

    /// <summary>Three runs, three logs that parse: two ended by THE RESET, one quit. 0 if so, 1 otherwise.</summary>
    private static int CheckPlaytestLogs()
    {
        var dir = ProjectSettings.GlobalizePath(PlaytestFolder);
        var logs = System.IO.Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => Spg.Playtest.PlaytestLog.FromJson(System.IO.File.ReadAllText(f))).ToList();
        var reasons = logs.Select(l => l.Records.OfType<Spg.Playtest.Records.RunEndedRecord>().SingleOrDefault()?.Reason ?? "none").ToList();
        GD.Print($"[long] playtest logs: {logs.Count} ({string.Join(", ", reasons)}), {logs.Sum(l => l.Records.Count)} records");
        ClearPlaytestFolder();
        var ok = logs.Count == 3 && reasons.Count(r => r == Spg.Playtest.PlaytestNames.EndReset) == 2 && reasons.Contains(Spg.Playtest.PlaytestNames.EndQuit);
        if (!ok)
        {
            GD.Print("[long] expected three playtest logs: reset, reset, quit");
        }

        return ok ? 0 : 1;
    }

    private static void ClearPlaytestFolder()
    {
        var dir = ProjectSettings.GlobalizePath(PlaytestFolder);
        if (System.IO.Directory.Exists(dir))
        {
            System.IO.Directory.Delete(dir, recursive: true);
        }
    }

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
