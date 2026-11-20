using Godot;

namespace StopPlayingGod.Tests;

/// <summary>
/// Developer tool (needs a real display or Xvfb, not --headless): fast-forwards the main scene and saves a
/// screenshot. Usage: godot --path godot res://Tests/Screenshot.tscn -- --years 30 --out shot.png [--laws] [--verdict] [--hour 12] [--board] [--prayer] [--playtest]
/// (<c>--prayer</c> waits for the next prayer after those years, so the card and the petitioner's light are in the shot;
/// <c>--playtest</c> records a playtest log into user://playtests-screenshot, so REC and the end-of-run questions show).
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
            }
        }

        _main = GD.Load<PackedScene>("res://Scenes/Main.tscn").Instantiate<Main>();
        _main.FixedSeed = 42;
        _main.PlaytestEnabled = _playtest; // screenshots are not playtests unless asked
        _main.PlaytestFolder = "user://playtests-screenshot";
        _main.TurboTicksPerFrame = 150;
        AddChild(_main);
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
            if (sim.Clock.YearAt(sim.State.Tick) < _years)
            {
                return;
            }

            if (_hour >= 0 && sim.Clock.HourOfDay(sim.State.Tick) != _hour)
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
            var adult = _prayer ? null : sim.State.Villagers.FirstOrDefault(v => v.Stage == Spg.Core.Model.LifeStage.Adult);
            _main.Villagers.Select(adult?.Id);
            _main.Hud.Board.Expanded = _board;
            if (_verdict)
            {
                _main.FxTimeScale = 0.01f;
                _main.UseReset();
            }

            _settleFrames = 90;
            return;
        }

        if (--_settleFrames > 0)
        {
            return;
        }

        var image = GetViewport().GetTexture().GetImage();
        var error = image.SavePng(_out);
        GD.Print($"Saved {_out}: {error}");
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }
}
