using Godot;
using Spg.Core.Runs;

namespace StopPlayingGod.Tests;

/// <summary>
/// Headless end-to-end check: loads the main scene, fast-forwards a few in-game years, uses Bless, Smite and
/// Reset through the same methods the HUD calls, waits for the Verdict screen, starts a new world, then exits
/// 0 ("SMOKE TEST PASSED") or 1 with the reason.
/// </summary>
public sealed partial class SmokeTest : Node
{
    private const int TimeoutFrames = 550;
    private const int Years = 4;

    private Main _main = null!;
    private Phase _phase = Phase.Growing;
    private int _frame;
    private int _keyStep;
    private double _expectedSpeed = double.NaN;

    private enum Phase
    {
        Growing,
        CheckingKeys,
        WaitingForPowers,
        WaitingForVerdict,
        Done,
    }

    public override void _Ready()
    {
        var scene = GD.Load<PackedScene>("res://Scenes/Main.tscn");
        if (scene?.Instantiate() is not Main main)
        {
            Fail("could not instantiate Main.tscn as Main");
            return;
        }

        _main = main;
        _main.FixedSeed = 42;
        _main.TurboTicksPerFrame = 200;
        _main.FxTimeScale = 0.05f;
        AddChild(_main);
    }

    public override void _Process(double delta)
    {
        if (_phase == Phase.Done)
        {
            return;
        }

        _frame++;
        try
        {
            Step();
        }
        catch (Exception ex)
        {
            Fail(ex.ToString());
            return;
        }

        if (_phase != Phase.Done && _frame > TimeoutFrames)
        {
            Fail($"timed out in phase {_phase} (tick {_main.Sim.State.Tick}, population {_main.Sim.State.Population})");
        }
    }

    private void Step()
    {
        var sim = _main.Sim;
        switch (_phase)
        {
            case Phase.Growing:
                if (sim.Clock.YearAt(sim.State.Tick) < Years)
                {
                    return;
                }

                _main.TurboTicksPerFrame = 1;
                CheckTopBarFits();
                Print($"after {Years} years: population {sim.State.Population}, food {sim.State.Food:0}, power {sim.State.DivinePower:0}, chaos {sim.State.Chaos:0}");
                _keyStep = 0;
                _phase = Phase.CheckingKeys;
                break;

            case Phase.CheckingKeys:
                if (!StepKeyCheck())
                {
                    return;
                }

                var target = sim.State.Villagers[^1];
                _main.Villagers.Select(target.Id);

                // Through the real input path: the keys the UI hints at must do what they say.
                Press(KeyBindings.Bless);
                Press(KeyBindings.Smite);
                _phase = Phase.WaitingForPowers;
                break;

            case Phase.WaitingForPowers:
                var log = sim.State.Log;
                if (log.Count(TownActionKinds.Bless) < 1 || log.Count(TownActionKinds.Smite) < 1)
                {
                    return;
                }

                Print($"keys {KeyBindings.Name(KeyBindings.Bless)} and {KeyBindings.Name(KeyBindings.Smite)} applied Bless and Smite; issuing THE RESET");
                _main.UseReset();
                _phase = Phase.WaitingForVerdict;
                break;

            case Phase.WaitingForVerdict:
                if (!_main.IsShowingVerdict)
                {
                    return;
                }

                var verdict = _main.Verdict.Current ?? throw new InvalidOperationException("Verdict screen has no verdict");
                if (sim.State.Population != 0 || !sim.State.RunEnded)
                {
                    throw new InvalidOperationException("Reset did not wipe the town");
                }

                if (verdict.Reasons.Count < 3)
                {
                    throw new InvalidOperationException($"Only {verdict.Reasons.Count} reasons");
                }

                Print($"verdict: {verdict.Outcome} – {verdict.Title}");
                foreach (var reason in verdict.Reasons)
                {
                    Print("  - " + reason);
                }

                _main.StartNewRun(43);
                if (_main.Sim.State.Population != 2 || _main.IsShowingVerdict)
                {
                    throw new InvalidOperationException("New world did not start cleanly");
                }

                _phase = Phase.Done;
                GD.Print("SMOKE TEST PASSED");
                GetTree().Quit(0);
                break;
        }
    }

    /// <summary>The top bar must fit the base 1280×720 viewport (1920×1080 scales the same layout up).</summary>
    private void CheckTopBarFits()
    {
        const float baseWidth = 1280;
        var viewport = GetViewport().GetVisibleRect().Size.X;
        var bar = _main.Hud.TopBar;
        var minimum = bar.GetCombinedMinimumSize().X;
        if (minimum > baseWidth || minimum > viewport)
        {
            throw new InvalidOperationException($"top bar needs {minimum:0} px but the viewport is {viewport:0} px (base {baseWidth:0})");
        }

        if (bar.GetGlobalRect().End.X > viewport + 0.5f)
        {
            throw new InvalidOperationException($"top bar ends at {bar.GetGlobalRect().End.X:0} px, past the {viewport:0} px viewport");
        }

        Print($"top bar fits: minimum width {minimum:0} px of {viewport:0} px");
    }

    private static void Print(string text) => GD.Print("[smoke] " + text);

    private static void Press(Key key)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = false });
    }

    /// <summary>
    /// One key per frame (parsed input is dispatched on the next frame): each speed key must select its configured
    /// speed, the pause key must pause and resume. Returns true when every key has been checked.
    /// </summary>
    private bool StepKeyCheck()
    {
        var speeds = Spg.Core.Config.ConfigLoader.LoadDefault().Presentation.Speeds;
        if (!double.IsNaN(_expectedSpeed) && Math.Abs(_main.Speed - _expectedSpeed) > 1e-9)
        {
            throw new InvalidOperationException($"key check {_keyStep}: speed is {_main.Speed}, expected {_expectedSpeed}");
        }

        if (_keyStep < speeds.Count)
        {
            Press(KeyBindings.Speed(_keyStep));
            _expectedSpeed = speeds[_keyStep];
        }
        else if (_keyStep == speeds.Count)
        {
            Press(KeyBindings.Pause);
            _expectedSpeed = 0;
        }
        else if (_keyStep == speeds.Count + 1)
        {
            Press(KeyBindings.Pause);
            _expectedSpeed = speeds[^1];
        }
        else
        {
            Print($"speed keys OK ({string.Join(", ", speeds)}), pause key OK");
            return true;
        }

        _keyStep++;
        return false;
    }

    private void Fail(string reason)
    {
        _phase = Phase.Done;
        GD.PrintErr("SMOKE TEST FAILED: " + reason);
        GetTree().Quit(1);
    }
}
