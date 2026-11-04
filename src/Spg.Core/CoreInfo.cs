namespace Spg.Core;

/// <summary>
/// Identifies the simulation library. Exists so the Godot layer and tools can show/verify
/// which Core build they are running against (handy when debugging mismatched builds).
/// </summary>
public static class CoreInfo
{
    /// <summary>Human-readable name of the game.</summary>
    public const string GameName = "STOP PLAYING GOD!";

    /// <summary>Semantic version of the Core simulation library.</summary>
    public const string Version = "0.1.0";
}
