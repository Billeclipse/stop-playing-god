using Godot;
using Spg.Core;

namespace StopPlayingGod;

/// <summary>
/// Root of the main scene. Placeholder for M1: proves the Godot project can reference Spg.Core.
/// </summary>
public sealed partial class Main : Node2D
{
    public override void _Ready()
    {
        GD.Print($"{CoreInfo.GameName} – Core v{CoreInfo.Version}");
    }
}
