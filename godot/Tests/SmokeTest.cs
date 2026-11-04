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

    private enum Phase
    {
        Growing,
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
                Print($"after {Years} years: population {sim.State.Population}, food {sim.State.Food:0}, power {sim.State.DivinePower:0}, chaos {sim.State.Chaos:0}");
                var target = sim.State.Villagers[^1];
                _main.Villagers.Select(target.Id);
                _main.UseBless();
                _main.UseSmite();
                _phase = Phase.WaitingForPowers;
                break;

            case Phase.WaitingForPowers:
                var log = sim.State.Log;
                if (log.Count(TownActionKinds.Bless) < 1 || log.Count(TownActionKinds.Smite) < 1)
                {
                    return;
                }

                Print("bless and smite applied; issuing THE RESET");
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

    private static void Print(string text) => GD.Print("[smoke] " + text);

    private void Fail(string reason)
    {
        _phase = Phase.Done;
        GD.PrintErr("SMOKE TEST FAILED: " + reason);
        GetTree().Quit(1);
    }
}
