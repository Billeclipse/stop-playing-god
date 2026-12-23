namespace Spg.Core;

/// <summary>
/// Identifies the simulation library. Exists so the Godot layer and tools can show/verify
/// which Core build they are running against (handy when debugging mismatched builds).
/// </summary>
public static class CoreInfo
{
    /// <summary>Human-readable name of the game.</summary>
    public const string GameName = "STOP PLAYING GOD!";

    /// <summary>
    /// The game's version (one for the whole game since v0.2.1): the assemblies' version in Directory.Build.props and the
    /// Godot project's <c>application/config/version</c> must match it (VersionTests). The playtest log stamps it.
    /// </summary>
    public const string Version = "0.3.0";
}
