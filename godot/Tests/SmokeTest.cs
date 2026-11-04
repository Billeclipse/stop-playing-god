using Godot;

namespace StopPlayingGod.Tests;

/// <summary>
/// Headless smoke test (M1 version): loads the main scene and exits with code 0.
/// </summary>
public sealed partial class SmokeTest : Node
{
    public override void _Ready()
    {
        var scene = GD.Load<PackedScene>("res://Scenes/Main.tscn");
        if (scene is null)
        {
            GD.PrintErr("SMOKE TEST FAILED: could not load Main.tscn");
            GetTree().Quit(1);
            return;
        }

        AddChild(scene.Instantiate());
        GD.Print("SMOKE TEST PASSED");
        GetTree().Quit(0);
    }
}
