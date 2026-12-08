using System.Globalization;
using Godot;

namespace StopPlayingGod.Tests;

/// <summary>
/// Frame-time probe (D92), reusable by later phases: runs the real game (seed 42, no commands) in a RENDERED window
/// until the town has <c>--people</c> villagers, then measures every frame for <c>--seconds</c> at each speed in
/// <c>--speeds</c> with vsync off, and prints the average and 99th-percentile frame time and the population at the
/// window's start, end and lowest (a town that falls apart during a fast window is visible). Uses only Main's public
/// knobs that existed before G2, so the same file measures older branches for a baseline.
/// Usage: godot --path godot res://Tests/Perf.tscn -- [--people 400] [--size 1280x720] [--seconds 60] [--speeds 1,4]
/// </summary>
public sealed partial class Perf : Node
{
    private const double WarmUpSeconds = 3;

    private readonly float[] _frames = new float[400_000];
    private int _people = 400;
    private Vector2I _size = new(1280, 720);
    private double _seconds = 60;
    private double[] _speeds = [1, 4];
    private Main _main = null!;
    private int _speedIndex = -1;
    private double _elapsed;
    private int _count;
    private int _startPeople;
    private int _minPeople;
    private ulong _last;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--people": _people = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--seconds": _seconds = double.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--speeds": _speeds = args[++i].Split(',').Select(s => double.Parse(s, CultureInfo.InvariantCulture)).ToArray(); break;
                case "--size":
                    var wh = args[++i].Split('x');
                    _size = new Vector2I(int.Parse(wh[0], CultureInfo.InvariantCulture), int.Parse(wh[1], CultureInfo.InvariantCulture));
                    break;
            }
        }

        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        var window = GetWindow();
        window.Borderless = true;
        window.Position = DisplayServer.ScreenGetPosition();
        window.Size = _size;
        _main = GD.Load<PackedScene>("res://Scenes/Main.tscn").Instantiate<Main>();
        _main.FixedSeed = 42;
        _main.PlaytestEnabled = false;
        _main.TurboTicksPerFrame = 150;
        AddChild(_main);
        GD.Print($"Perf: {RenderingServer.GetVideoAdapterName()} ({RenderingServer.GetVideoAdapterVendor()}), {OS.GetProcessorName()}, window {_size.X}x{_size.Y}, vsync off");
    }

    public override void _Process(double delta)
    {
        var now = Time.GetTicksUsec();
        var frameMs = _last == 0 ? 0 : (now - _last) / 1000f;
        _last = now;
        if (_speedIndex < 0)
        {
            if (_main.Sim.State.Population < _people)
            {
                return;
            }

            _main.TurboTicksPerFrame = 0;
            Next();
            return;
        }

        _elapsed += delta;
        if (_elapsed < WarmUpSeconds)
        {
            return;
        }

        var population = _main.Sim.State.Population;
        if (_count == 0)
        {
            _startPeople = population;
            _minPeople = population;
        }

        _minPeople = Math.Min(_minPeople, population);
        if (_count < _frames.Length)
        {
            _frames[_count++] = frameMs;
        }

        if (_elapsed >= WarmUpSeconds + _seconds)
        {
            Report();
            Next();
        }
    }

    private void Next()
    {
        _speedIndex++;
        if (_speedIndex >= _speeds.Length)
        {
            GetTree().Quit();
            return;
        }

        _main.SetSpeed(_speeds[_speedIndex]);
        _elapsed = 0;
        _count = 0;
    }

    private void Report()
    {
        var sorted = _frames.AsSpan(0, _count).ToArray();
        Array.Sort(sorted);
        var average = sorted.Length == 0 ? 0 : sorted.Average();
        var p99 = sorted.Length == 0 ? 0 : sorted[Math.Min(sorted.Length - 1, (int)Math.Ceiling(sorted.Length * 0.99) - 1)];
        var sim = _main.Sim;
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"PERF {_size.X}x{_size.Y} speed {_speeds[_speedIndex]}x: {_count} frames in {_seconds:0} s, avg {average:0.00} ms ({1000 / Math.Max(0.001, average):0} fps), p99 {p99:0.00} ms, max {sorted[^1]:0.00} ms; people {_startPeople} -> {sim.State.Population} (min {_minPeople}), year {sim.Clock.YearAt(sim.State.Tick)}"));
    }
}
